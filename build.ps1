# Tests, then builds the overlay, launcher, recorder and LiveSplit autosplitter into bin\.
# Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.
param(
    [string] $Output = (Join-Path $PSScriptRoot 'bin'),
    # The smoke test needs a graphics card and the DirectX 9 extras, which build servers lack.
    [switch] $SkipSmokeTest,
    # Also has programs hang on purpose, to test that the overlay closes them. Takes a minute more.
    [switch] $TestHangs,
    # For a release: v1.2.3 or v1.2.3-beta.4. Also writes the file LiveSplit looks at for updates.
    [string] $Tag
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = @()
if ($Tag) {
    if ($Tag -cnotmatch '^v(\d+)\.(\d+)\.(\d+)(-[a-z]+(\.(\d+))?)?$') {
        throw "A release tag looks like v1.2.3 or v1.2.3-beta.4, not '$Tag'."
    }

    # LiveSplit compares only numbers, so the last one puts the betas in order and the release after them.
    $revision = if (-not $Matches[4]) { 1000 } elseif ($Matches[6]) { [int]$Matches[6] } else { 0 }
    $number = "$($Matches[1]).$($Matches[2]).$($Matches[3]).$revision"
    $version = @("-p:Version=$($Tag.Substring(1))", "-p:AssemblyVersion=$number", "-p:FileVersion=$number")
}

function Invoke-Dotnet {
    dotnet @args
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# The native compiler finds the C++ linker through vswhere, which is not on PATH by default.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
$native = @()
$recorder = Join-Path $PSScriptRoot 'LCGoL.Recorder'
$recorderPublished = $false
if (Test-Path $installer) {
    $env:PATH = "$env:PATH;$installer"
    $find = @('-latest', '-prerelease', '-products', '*', '-property', 'installationPath')
    if (-not (vswhere @find -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64)) {
        # A failed Visual Studio update can leave the compiler installed but not registered.
        # If so, set up its environment by hand and tell .NET to use it.
        $tools = Join-Path (vswhere @find) 'VC\Auxiliary\Build'
        $vcvars = Join-Path $tools 'vcvarsamd64_x86.bat'
        if (Test-Path $vcvars) {
            Write-Warning 'The C++ workload is not registered; using the installed compiler directly.'

            # The recorder is 64-bit and needs the other environment, so it is published in its own
            # shell before this one is set up for 32-bit.
            $vcvars64 = Join-Path $tools 'vcvars64.bat'
            cmd /c "`"$vcvars64`" >nul 2>&1 && dotnet publish `"$recorder`" -c Release -o `"$Output`" -p:IlcUseEnvironmentalTools=true $version"
            if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
            $recorderPublished = $true

            cmd /c "`"$vcvars`" >nul 2>&1 && set" | ForEach-Object {
                if ($_ -match '^([^=]+)=(.*)$') { Set-Item "env:$($Matches[1])" $Matches[2] }
            }
            $native = @('-p:IlcUseEnvironmentalTools=true')
        }
    }
}

Invoke-Dotnet test --project (Join-Path $PSScriptRoot 'LCGoL.Core.Tests')
if (-not $recorderPublished) { Invoke-Dotnet publish $recorder -c Release -o $Output @version }
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Launcher') -c Release -o $Output @native @version
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Overlay') -c Release -o $Output @native @version
# Last, because it carries the others inside it.
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LiveSplit.LCGoL') -c Release -o $Output "-p:OverlayFiles=$((Resolve-Path $Output).Path)" @version
if ($Tag) {
    @"
<?xml version="1.0" encoding="utf-8"?>
<updates>
  <update version="$number">
    <files>
      <file path="LiveSplit.LCGoL.dll" localPath="Components/LiveSplit.LCGoL.dll" status="changed" />
    </files>
    <changelog>
      <change>What is new: https://github.com/0Seren/LCGoLSpeedrunOverlay/releases/tag/$Tag</change>
    </changelog>
  </update>
</updates>
"@ | Set-Content (Join-Path $Output 'update.LiveSplit.LCGoL.xml')
}
if ($SkipSmokeTest) {
    Write-Warning 'Smoke test skipped as asked.'
} elseif (Get-Process lcgol -ErrorAction Ignore) {
    Write-Warning 'Smoke test skipped: the running game holds the screen.'
} else {
    $overlay = Join-Path $Output 'LCGoL.Overlay.dll'
    Invoke-Dotnet run --project (Join-Path $PSScriptRoot 'LCGoL.Overlay.SmokeTest') -c Release -- $overlay --recorder (Join-Path $Output 'LCGoL.Recorder.exe')

    # Windows treats a program differently the first time it runs, so also run a copy that it has not seen before.
    # Built there rather than copied, because where it is normally built depends on the environment set up above.
    $copy = Join-Path ([IO.Path]::GetTempPath()) "lcgol-smoke-$([Guid]::NewGuid().ToString('N'))"
    Invoke-Dotnet build (Join-Path $PSScriptRoot 'LCGoL.Overlay.SmokeTest') -c Release -o $copy
    & (Join-Path $copy 'LCGoL.Overlay.SmokeTest.exe') $overlay
    $result = $LASTEXITCODE
    Remove-Item $copy -Recurse -Force -ErrorAction Ignore
    if ($result -ne 0) { Write-Error 'The smoke test failed as a new program.' -ErrorAction Continue; exit $result }

    if ($TestHangs) {
        Invoke-Dotnet run --project (Join-Path $PSScriptRoot 'LCGoL.Overlay.SmokeTest') -c Release -- $overlay --hangs
    }
}
