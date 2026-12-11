#Requires -Version 5.1
<#
.SYNOPSIS
    Builds Android APK (preview/debug or signed release) and verifies non-empty artifact + SHA-256.
#>
[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Mode = "Debug",
    [string]$OutputApk = ""
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "_UnityCommon.ps1")

$Unity = Resolve-UnityExe -ProjectRoot $ProjectRoot
Initialize-WorkspaceTemp -ProjectRoot $ProjectRoot
# Keep Gradle cache and daemon home on workspace drive (D:) instead of low-space C:
$gradleHome = Join-Path $ProjectRoot "Temp\GradleHome"
New-Item -ItemType Directory -Path $gradleHome -Force | Out-Null
$env:GRADLE_USER_HOME = $gradleHome
$LogsDir = Join-Path $ProjectRoot "Logs"
$BuildDir = Join-Path $ProjectRoot "Builds\Android"
New-Item -ItemType Directory -Path $LogsDir -Force | Out-Null
New-Item -ItemType Directory -Path $BuildDir -Force | Out-Null

if ([string]::IsNullOrWhiteSpace($OutputApk)) {
    $OutputApk = Join-Path $BuildDir ("LIFE-Android-{0}.apk" -f $Mode.ToLowerInvariant())
}

$logFile = Join-Path $LogsDir "android-build.log"
$env:LIFE_BUILD_MODE = $Mode
$env:LIFE_BUILD_OUTPUT = $OutputApk

Write-Output ("==> Building Android APK ({0}) -> {1}" -f $Mode, $OutputApk)
$code = Invoke-UnityBatch -UnityExe $Unity -Arguments @(
    "-batchmode", "-quit", "-nographics",
    "-projectPath", $ProjectRoot,
    "-buildTarget", "Android",
    "-executeMethod", "Life.Editor.BuildAutomation.BuildAndroid",
    "-logFile", $logFile
)
if ($code -ne 0) {
    throw ("Unity Android build failed with exit code {0}. See {1}" -f $code, $logFile)
}

if (-not (Test-Path $OutputApk)) {
    throw ("Expected APK not found at: {0}" -f $OutputApk)
}

$fileInfo = Get-Item $OutputApk
if ($fileInfo.Length -le 0) {
    throw ("APK is empty (0 bytes): {0}" -f $OutputApk)
}

$hash = (Get-FileHash -Path $OutputApk -Algorithm SHA256).Hash
$checksumFile = "$OutputApk.sha256"
("{0}  {1}" -f $hash.ToLowerInvariant(), $fileInfo.Name) | Set-Content -Path $checksumFile -Encoding ASCII

Write-Output ("BUILD SUCCEEDED: {0}" -f $OutputApk)
Write-Output ("  Size: {0:N0} bytes ({1:N2} MB)" -f $fileInfo.Length, ($fileInfo.Length / 1MB))
Write-Output ("  SHA256: {0}" -f $hash.ToLowerInvariant())
Write-Output ("  Checksum saved: {0}" -f $checksumFile)
