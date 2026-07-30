[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$simulatorProject = Join-Path $projectRoot "src\LightController.Simulator"
$wpfProject = Join-Path $projectRoot "src\LightController.Wpf"

$simulator = Start-Process `
    -FilePath "dotnet" `
    -ArgumentList @("run", "--project", $simulatorProject) `
    -PassThru

try
{
    Start-Sleep -Seconds 1
    dotnet run --project $wpfProject
}
finally
{
    if (!$simulator.HasExited)
    {
        Stop-Process -Id $simulator.Id
    }
}

