# Builds the overlay and launcher into src\bin.
# Needs the .NET 11 SDK and the "Desktop development with C++" workload in Visual Studio.
$ErrorActionPreference = 'Stop'
$output = Join-Path $PSScriptRoot 'bin'

# The native compiler finds the C++ linker through vswhere, which is not on PATH by default.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if (Test-Path $installer) { $env:PATH = "$env:PATH;$installer" }

dotnet publish (Join-Path $PSScriptRoot 'Launcher') -c Release -o $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet publish (Join-Path $PSScriptRoot 'Overlay') -c Release -o $output
exit $LASTEXITCODE
