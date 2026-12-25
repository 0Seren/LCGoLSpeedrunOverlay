# Tests, then builds the overlay and launcher into src\bin.
# Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.
param(
    [string] $Output = (Join-Path $PSScriptRoot 'bin'),
    # The smoke test needs a graphics card and the DirectX 9 extras, which build servers lack.
    [switch] $SkipSmokeTest
)
$ErrorActionPreference = 'Stop'
# global.json at the repository root selects the test runner.
Set-Location (Split-Path $PSScriptRoot)

function Invoke-Dotnet {
    dotnet @args
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# The native compiler finds the C++ linker through vswhere, which is not on PATH by default.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
$native = @()
if (Test-Path $installer) {
    $env:PATH = "$env:PATH;$installer"
    $find = @('-latest', '-prerelease', '-products', '*', '-property', 'installationPath')
    if (-not (vswhere @find -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64)) {
        # A failed Visual Studio update can leave the compiler installed but not registered.
        # If so, set up its environment by hand and tell .NET to use it.
        $vcvars = Join-Path (vswhere @find) 'VC\Auxiliary\Build\vcvarsamd64_x86.bat'
        if (Test-Path $vcvars) {
            Write-Warning 'The C++ workload is not registered; using the installed compiler directly.'
            cmd /c "`"$vcvars`" >nul 2>&1 && set" | ForEach-Object {
                if ($_ -match '^([^=]+)=(.*)$') { Set-Item "env:$($Matches[1])" $Matches[2] }
            }
            $native = @('-p:IlcUseEnvironmentalTools=true')
        }
    }
}

Invoke-Dotnet test --project (Join-Path $PSScriptRoot 'LCGoL.Core.Tests')
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Launcher') -c Release -o $Output @native
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'LCGoL.Overlay') -c Release -o $Output @native
if ($SkipSmokeTest) {
    Write-Warning 'Smoke test skipped as asked.'
} elseif (Get-Process lcgol -ErrorAction Ignore) {
    Write-Warning 'Smoke test skipped: the running game holds the screen.'
} else {
    Invoke-Dotnet run --project (Join-Path $PSScriptRoot 'LCGoL.Overlay.SmokeTest') -c Release -- (Join-Path $Output 'LCGoL.Overlay.dll')
}
