# Tests, then builds the overlay, launcher, recorder and LiveSplit autosplitter into bin\.
# Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.
param(
    [string] $Output = (Join-Path $PSScriptRoot 'bin'),
    # The smoke test needs a graphics card and the DirectX 9 extras, which build servers lack.
    [switch] $SkipSmokeTest
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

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
            cmd /c "`"$vcvars64`" >nul 2>&1 && dotnet publish `"$recorder`" -c Release -o `"$Output`" -p:IlcUseEnvironmentalTools=true"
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
if (-not $recorderPublished) { Invoke-Dotnet publish $recorder -c Release -o $Output }
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Launcher') -c Release -o $Output @native
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Overlay') -c Release -o $Output @native
# Last, because it carries the others inside it.
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LiveSplit.LCGoL') -c Release -o $Output "-p:OverlayFiles=$((Resolve-Path $Output).Path)"
if ($SkipSmokeTest) {
    Write-Warning 'Smoke test skipped as asked.'
} elseif (Get-Process lcgol -ErrorAction Ignore) {
    Write-Warning 'Smoke test skipped: the running game holds the screen.'
} else {
    Invoke-Dotnet run --project (Join-Path $PSScriptRoot 'LCGoL.Overlay.SmokeTest') -c Release -- (Join-Path $Output 'LCGoL.Overlay.dll') --recorder (Join-Path $Output 'LCGoL.Recorder.exe')
}
