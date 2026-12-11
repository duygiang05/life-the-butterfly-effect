#Requires -Version 5.1
<#
.SYNOPSIS
    Runs deterministic Unity Editor setup and asset/scene/prefab/UI generators for LIFE.
    Pass -StepByStep to invoke each Editor entry point in an isolated Unity process.
#>
[CmdletBinding()]
param(
    [switch]$StepByStep
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "_UnityCommon.ps1")

$Unity = Resolve-UnityExe -ProjectRoot $ProjectRoot
Initialize-WorkspaceTemp -ProjectRoot $ProjectRoot
$LogsDir = Join-Path $ProjectRoot "Logs"
if (-not (Test-Path $LogsDir)) { New-Item -ItemType Directory -Path $LogsDir -Force | Out-Null }

# Ensure TMP Essential Resources are imported before running UIBuilder (ImportPackage is synchronous via CLI -importPackage)
$tmpSettings = Join-Path $ProjectRoot "Assets\TextMesh Pro\Resources\TMP Settings.asset"
if (-not (Test-Path $tmpSettings)) {
    $pkgCache = Join-Path $ProjectRoot "Library\PackageCache"
    $tmpPkg = Get-ChildItem -Path $pkgCache -Filter "TMP Essential Resources.unitypackage" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -ne $tmpPkg) {
        Write-Output ("==> Importing TMP Essential Resources ({0})..." -f $tmpPkg.Name)
        $tmpLog = Join-Path $LogsDir "import-tmp.log"
        $tmpCode = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
            "-batchmode", "-quit", "-nographics",
            "-projectPath", $ProjectRoot,
            "-importPackage", $tmpPkg.FullName,
            "-logFile", $tmpLog
        )
        if ($tmpCode -ne 0) {
            throw ("TMP Essential Resources import failed (exit {0}). See {1}" -f $tmpCode, $tmpLog)
        }
        Write-Output "    PASS: TMP Essential Resources imported."
    }
}

if (-not $StepByStep) {
    $logFile = Join-Path $LogsDir "setup-full.log"
    Write-Output "==> Running Full M1 Setup Pipeline (Life.Editor.ProjectSetup.RunFullPipeline)..."
    $code = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
        "-batchmode", "-quit", "-nographics",
        "-projectPath", $ProjectRoot,
        "-executeMethod", "Life.Editor.ProjectSetup.RunFullPipeline",
        "-logFile", $logFile
    )
    if ($code -ne 0) {
        throw ("Full M1 Setup Pipeline failed with exit code {0}. Inspect log: {1}" -f $code, $logFile)
    }
    Write-Output "PASS: All Unity setup & generation steps completed successfully."
    exit 0
}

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
    $code = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
        "-batchmode", "-quit", "-nographics",
        "-projectPath", $ProjectRoot,
        "-executeMethod", $step.Method,
        "-logFile", $logFile
    )
    if ($code -ne 0) {
        throw ("Step '{0}' failed with exit code {1}. Inspect log: {2}" -f $step.Name, $code, $logFile)
    }
    Write-Output ("    PASS: {0}" -f $step.Name)
}

Write-Output "All Unity setup & generation steps completed successfully."
