#Requires -Version 5.1
<#
.SYNOPSIS
    Installs required .NET SDK (if missing) and produces a Release build of LastAdded.
.DESCRIPTION
    - Verifies the .NET 10 SDK is installed; if not, installs it via winget.
    - Restores NuGet packages.
    - Publishes a framework-dependent single-file Release build for win-x64.
    Output lands in LastAdded\bin\Release\net10.0-windows\win-x64\publish\
    Requires .NET 10 Desktop Runtime on the target machine.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RequiredSdkMajor = 10
$ProjectPath      = Join-Path $PSScriptRoot 'LastAdded\LastAdded.csproj'

# ---------------------------------------------------------------------------
# 1. Ensure dotnet CLI is available
# ---------------------------------------------------------------------------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "dotnet CLI not found on PATH. Please install the .NET $RequiredSdkMajor SDK and re-run this script."
    exit 1
}

# ---------------------------------------------------------------------------
# 2. Check for a compatible SDK (major version match is sufficient)
# ---------------------------------------------------------------------------
$installedSdks = dotnet --list-sdks 2>$null |
    Where-Object { $_ -match "^$RequiredSdkMajor\." }

if (-not $installedSdks) {
    Write-Host ".NET $RequiredSdkMajor SDK not found. Attempting install via winget..." -ForegroundColor Yellow

    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
        Write-Error "winget not available. Install the .NET $RequiredSdkMajor SDK manually from https://dot.net/download and re-run."
        exit 1
    }

    winget install --id Microsoft.DotNet.SDK.$RequiredSdkMajor --exact --accept-source-agreements --accept-package-agreements
    if ($LASTEXITCODE -ne 0) {
        Write-Error "winget install failed (exit $LASTEXITCODE). Install the .NET $RequiredSdkMajor SDK manually and re-run."
        exit 1
    }

    # Refresh PATH so dotnet picks up the new SDK in the same session
    $env:PATH = [System.Environment]::GetEnvironmentVariable('PATH', 'Machine') + ';' +
                [System.Environment]::GetEnvironmentVariable('PATH', 'User')

    Write-Host ".NET $RequiredSdkMajor SDK installed successfully." -ForegroundColor Green
}
else {
    Write-Host ".NET $RequiredSdkMajor SDK found: $($installedSdks -join ', ')" -ForegroundColor Green
}

# ---------------------------------------------------------------------------
# 3. Restore & Release build
# ---------------------------------------------------------------------------
Write-Host "`nPublishing framework-dependent single-file Release (win-x64)..." -ForegroundColor Cyan
$publishDir = Join-Path $PSScriptRoot 'LastAdded\bin\Release\net10.0-windows\win-x64\publish'
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish $ProjectPath --configuration Release --runtime win-x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "`nBuild complete." -ForegroundColor Green
Write-Host "Output: $(Join-Path $PSScriptRoot 'LastAdded\bin\Release\net10.0-windows\win-x64\publish')"
