#Requires -Version 5.1
<#
.SYNOPSIS
    Runs standalone Pure C# Domain/Application/Catalog tests AND Unity EditMode/PlayMode tests.
#>
[CmdletBinding()]
param(
    [switch]$DomainOnly,
    [switch]$SkipPlayMode
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$LogsDir = Join-Path $ProjectRoot "Logs"
if (-not (Test-Path $LogsDir)) { New-Item -ItemType Directory -Path $LogsDir -Force | Out-Null }

# 1. Standalone Pure C# Domain & Catalog tests (always runs even without Unity)
& (Join-Path $PSScriptRoot "Run-DomainTests.ps1")
if ($LASTEXITCODE -ne 0) {
    throw "Standalone Pure C# Domain tests failed."
}

if ($DomainOnly) {
    Write-Output "DomainOnly switch specified; skipping Unity Test Framework runs."
    exit 0
}

# 2. Unity EditMode & PlayMode tests
. (Join-Path $PSScriptRoot "_UnityCommon.ps1")
$Unity = Resolve-UnityExe -ProjectRoot $ProjectRoot
Initialize-WorkspaceTemp -ProjectRoot $ProjectRoot

$editXml = Join-Path $LogsDir "editmode.xml"
$editLog = Join-Path $LogsDir "editmode.log"
Write-Output "==> Running Unity EditMode tests..."
$editCode = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
    "-batchmode", "-nographics",
    "-projectPath", $ProjectRoot,
    "-runTests", "-testPlatform", "EditMode",
    "-testResults", $editXml,
    "-logFile", $editLog
)
if ($editCode -ne 0) {
    throw ("Unity EditMode tests failed (exit {0}). See {1} and {2}" -f $editCode, $editXml, $editLog)
}
if (-not (Test-Path $editXml)) {
    throw "EditMode test results XML was not created."
}
Write-Output ("    PASS: EditMode tests -> {0}" -f $editXml)

if (-not $SkipPlayMode) {
    $playXml = Join-Path $LogsDir "playmode.xml"
    $playLog = Join-Path $LogsDir "playmode.log"
    Write-Output "==> Running Unity PlayMode tests..."
    $playCode = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
        "-batchmode",
        "-projectPath", $ProjectRoot,
        "-runTests", "-testPlatform", "PlayMode",
        "-testResults", $playXml,
        "-logFile", $playLog
    )
    if ($playCode -ne 0) {
        throw ("Unity PlayMode tests failed (exit {0}). See {1} and {2}" -f $playCode, $playXml, $playLog)
    }
    if (-not (Test-Path $playXml)) {
        throw "PlayMode test results XML was not created."
    }
    Write-Output ("    PASS: PlayMode tests -> {0}" -f $playXml)
}

Write-Output "All tests passed."
