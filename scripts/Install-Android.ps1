#Requires -Version 5.1
<#
.SYNOPSIS
    Installs verified APK onto an authorized connected Android device via ADB.
#>
[CmdletBinding()]
param(
    [string]$ApkPath = "",
    [string]$Serial = ""
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($ApkPath)) {
    $ApkPath = Join-Path $ProjectRoot "Builds\Android\LIFE-Android-debug.apk"
}
if (-not (Test-Path $ApkPath)) {
    throw ("APK not found: {0}. Run scripts/Build-Android.ps1 first." -f $ApkPath)
}

$adbPath = $null
$adbCmd = Get-Command adb -ErrorAction SilentlyContinue
if ($null -ne $adbCmd) {
    $adbPath = $adbCmd.Source
} else {
    $sdkAdb = Join-Path $env:LOCALAPPDATA "Android\Sdk\platform-tools\adb.exe"
    if (Test-Path $sdkAdb) { $adbPath = $sdkAdb }
}
if ($null -eq $adbPath) {
    throw "adb.exe not found in PATH or LOCALAPPDATA\Android\Sdk\platform-tools."
}

$deviceLines = @(& $adbPath devices | Select-Object -Skip 1 | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '\s+device$' })
if ($deviceLines.Count -eq 0) {
    throw "No authorized Android device connected. Enable USB debugging and authorize this PC."
}
if ([string]::IsNullOrWhiteSpace($Serial)) {
    if ($deviceLines.Count -gt 1) {
        throw "Multiple Android devices connected. Pass -Serial <deviceSerial> explicitly."
    }
    $Serial = ($deviceLines[0] -split '\s+')[0]
}

Write-Output ("==> Installing {0} onto device {1}..." -f $ApkPath, $Serial)
& $adbPath -s $Serial install -r $ApkPath
if ($LASTEXITCODE -ne 0) {
    throw ("adb install failed with exit code {0}." -f $LASTEXITCODE)
}

$model = (& $adbPath -s $Serial shell getprop ro.product.model).Trim()
$androidVer = (& $adbPath -s $Serial shell getprop ro.build.version.release).Trim()
Write-Output ("INSTALL SUCCEEDED on {0} (Android {1}, serial={2})" -f $model, $androidVer, $Serial)
