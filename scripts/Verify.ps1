[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$solutionPath = Join-Path $projectRoot "LightController.sln"

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & dotnet @Arguments

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

Write-Host "== .NET SDK =="
Invoke-DotNet -Arguments @("--info")

Write-Host "`n== Restore =="
Invoke-DotNet -Arguments @("restore", $solutionPath)

Write-Host "`n== Build =="
Invoke-DotNet -Arguments @(
    "build",
    $solutionPath,
    "-c",
    "Debug",
    "--no-restore"
)

Write-Host "`n== Test =="
Invoke-DotNet -Arguments @(
    "test",
    $solutionPath,
    "-c",
    "Debug",
    "--no-build"
)

Write-Host "`nVerification completed successfully."
