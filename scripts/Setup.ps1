#Requires -Version 5.1
<#
.SYNOPSIS
    Runs deterministic Unity Editor setup and asset/scene/prefab/UI generators for LIFE.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "_UnityCommon.ps1")

$Unity = Resolve-UnityExe -ProjectRoot $ProjectRoot
$LogsDir = Join-Path $ProjectRoot "Logs"
if (-not (Test-Path $LogsDir)) { New-Item -ItemType Directory -Path $LogsDir -Force | Out-Null }

$steps = @(
    @{ Name = "ProjectSetup";     Method = "Life.Editor.ProjectSetup.Run";          Log = "setup.log" },
    @{ Name = "AssetPipeline";    Method = "Life.Editor.AssetPipeline.ImportAll";   Log = "assets.log" },
    @{ Name = "MapGenerator";     Method = "Life.Editor.MapGenerator.GeneratePilot"; Log = "map.log" },
    @{ Name = "PrefabGenerator";  Method = "Life.Editor.PrefabGenerator.Run";       Log = "prefabs.log" },
    @{ Name = "UIBuilder";        Method = "Life.Editor.UIBuilder.Run";             Log = "ui.log" },
    @{ Name = "SceneGenerator";   Method = "Life.Editor.SceneGenerator.Run";        Log = "scenes.log" },
    @{ Name = "CatalogValidator"; Method = "Life.Editor.CatalogValidator.Run";      Log = "catalog.log" },
    @{ Name = "ProjectValidator"; Method = "Life.Editor.ProjectValidator.Run";      Log = "validate.log" }
)

foreach ($step in $steps) {
    $logFile = Join-Path $LogsDir $step.Log
    Write-Output ("==> Running {0} ({1})..." -f $step.Name, $step.Method)
    & $Unity -batchmode -quit -nographics -projectPath $ProjectRoot -executeMethod $step.Method -logFile $logFile
    if ($LASTEXITCODE -ne 0) {
        throw ("Step '{0}' failed with exit code {1}. Inspect log: {2}" -f $step.Name, $LASTEXITCODE, $logFile)
    }
    Write-Output ("    PASS: {0}" -f $step.Name)
}

Write-Output "All Unity setup & generation steps completed successfully."
