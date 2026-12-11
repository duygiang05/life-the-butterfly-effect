#Requires -Version 5.1
<#
.SYNOPSIS
    Preflight environment check for LIFE — The Butterfly Effect (Unity 6 LTS / Android).
.DESCRIPTION
    Checks Git, Unity Hub/Editor (including MSIX Store Hub and custom Hub install roots like D:\unity),
    Android Build Support (SDK/NDK/OpenJDK), license presence (never dumps contents), .NET tooling,
    Python/Pillow, ADB, and disk space. Saves non-secret report to docs/evidence/M0/preflight.txt.
#>
[CmdletBinding()]
param(
    [string]$OutputPath = ""
)

$ErrorActionPreference = 'Continue'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "_UnityCommon.ps1")

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot "docs\evidence\M0\preflight.txt"
}

$lines = New-Object System.Collections.Generic.List[string]
function Add-Line([string]$text) {
    $lines.Add($text)
    Write-Output $text
}

Add-Line ("=== LIFE Preflight Report ({0}) ===" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss zzz"))
Add-Line ("Project Root: {0}" -f $ProjectRoot)
Add-Line ("OS: {0}" -f [System.Environment]::OSVersion.VersionString)

# Disk space
Add-Line ""
Add-Line "[Disk Space]"
foreach ($drive in @('C', 'D')) {
    $d = Get-PSDrive -Name $drive -ErrorAction SilentlyContinue
    if ($null -ne $d) {
        $freeGb = [math]::Round($d.Free / 1GB, 2)
        $usedGb = [math]::Round($d.Used / 1GB, 2)
        Add-Line ("  {0}: Free={1} GB, Used={2} GB" -f $drive, $freeGb, $usedGb)
    }
}

# Git
Add-Line ""
Add-Line "[Git]"
$gitCmd = Get-Command git -ErrorAction SilentlyContinue
if ($null -ne $gitCmd) {
    $gitVer = (& git --version 2>&1) -join ' '
    Add-Line ("  Version: {0}" -f $gitVer)
    Push-Location $ProjectRoot
    $branch = (& git rev-parse --abbrev-ref HEAD 2>&1) -join ' '
    $commit = (& git rev-parse --short HEAD 2>&1) -join ' '
    Pop-Location
    Add-Line ("  Branch: {0} | Commit: {1}" -f $branch, $commit)
} else {
    Add-Line "  STATUS: MISSING"
}

# ProjectVersion.txt
Add-Line ""
Add-Line "[ProjectVersion]"
$pvPath = Join-Path $ProjectRoot "ProjectSettings\ProjectVersion.txt"
if (Test-Path $pvPath) {
    foreach ($l in (Get-Content $pvPath)) {
        Add-Line ("  {0}" -f $l)
    }
} else {
    Add-Line "  ProjectSettings/ProjectVersion.txt not found"
}

# Unity Hub & Editor discovery
Add-Line ""
Add-Line "[Unity Hub & Editor]"
$unityFound = $null
if (-not [string]::IsNullOrWhiteSpace($env:UNITY_EXE) -and (Test-Path $env:UNITY_EXE)) {
    $unityFound = $env:UNITY_EXE
    Add-Line ("  UNITY_EXE: {0}" -f $unityFound)
}

$hubFound = $false
$hubCandidates = @(
    "C:\Program Files\Unity Hub\Unity Hub.exe",
    (Join-Path $env:LOCALAPPDATA "Programs\Unity Hub\Unity Hub.exe"),
    "D:\Unity Hub\Unity Hub.exe"
)
foreach ($hc in $hubCandidates) {
    if (Test-Path $hc) {
        $hubFound = $true
        Add-Line ("  Unity Hub: {0}" -f $hc)
    }
}
if (-not $hubFound) {
    $msixHub = Get-AppxPackage -Name "UnityTechnologies.UnityHub" -ErrorAction SilentlyContinue
    if ($null -ne $msixHub) {
        $hubFound = $true
        Add-Line ("  Unity Hub (Store/MSIX): v{0}" -f $msixHub.Version)
    }
}
if (-not $hubFound) {
    Add-Line "  Unity Hub: NOT FOUND"
}

$hasLicense = (Test-Path "$env:ProgramData\Unity\Unity_lic.ulf")
Add-Line ("  Unity License File Present: {0}" -f $hasLicense)

$editorRoots = Get-UnitySearchRoots
$editors = New-Object System.Collections.Generic.List[string]
foreach ($er in $editorRoots) {
    if (Test-Path $er) {
        Get-ChildItem $er -Directory -ErrorAction SilentlyContinue | ForEach-Object {
            $exe = Join-Path $_.FullName "Editor\Unity.exe"
            if (Test-Path $exe) {
                $editors.Add($exe)
                if ($null -eq $unityFound) { $unityFound = $exe }
                $androidDir = Join-Path $_.FullName "Editor\Data\PlaybackEngines\AndroidPlayer"
                $hasAndroid = Test-Path $androidDir
                $hasSdk = Test-Path (Join-Path $androidDir "SDK")
                $hasNdk = Test-Path (Join-Path $androidDir "NDK")
                $hasJdk = Test-Path (Join-Path $androidDir "OpenJDK")
                Add-Line ("  Editor: {0} | Path={1} | Android={2} (SDK={3}, NDK={4}, OpenJDK={5})" -f $_.Name, $exe, $hasAndroid, $hasSdk, $hasNdk, $hasJdk)
            }
        }
    }
}
if ($editors.Count -eq 0 -and $null -eq $unityFound) {
    Add-Line "  Unity Editor: NOT FOUND (BLOCKER-001)"
}

# C# / .NET tooling
Add-Line ""
Add-Line "[C# / .NET Tooling]"
$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if ($null -ne $dotnetCmd) {
    $sdks = (& dotnet --list-sdks 2>&1) -join '; '
    if ([string]::IsNullOrWhiteSpace($sdks)) { $sdks = "(none)" }
    Add-Line ("  dotnet SDKs: {0}" -f $sdks)
} else {
    Add-Line "  dotnet: NOT FOUND"
}
$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Add-Line ("  .NET Framework csc.exe: {0}" -f (Test-Path $cscPath))

# Python / Pillow
Add-Line ""
Add-Line "[Python]"
$pyCmd = Get-Command python -ErrorAction SilentlyContinue
if ($null -ne $pyCmd) {
    $pyVer = (& python --version 2>&1) -join ' '
    $pilVer = (& python -c "import PIL; print(PIL.__version__)" 2>&1) -join ' '
    Add-Line ("  Python: {0} | Pillow: {1}" -f $pyVer, $pilVer)
} else {
    Add-Line "  Python: NOT FOUND"
}

# ADB & Android SDK
Add-Line ""
Add-Line "[Android SDK / ADB]"
$adbPath = $null
$adbCmd = Get-Command adb -ErrorAction SilentlyContinue
if ($null -ne $adbCmd) {
    $adbPath = $adbCmd.Source
} else {
    $sdkAdb = Join-Path $env:LOCALAPPDATA "Android\Sdk\platform-tools\adb.exe"
    if (Test-Path $sdkAdb) { $adbPath = $sdkAdb }
}
if ($null -ne $adbPath) {
    Add-Line ("  ADB: {0}" -f $adbPath)
    $devOut = & $adbPath devices 2>&1
    foreach ($dl in $devOut) {
        if (-not [string]::IsNullOrWhiteSpace($dl)) {
            Add-Line ("    {0}" -f $dl)
        }
    }
} else {
    Add-Line "  ADB: NOT FOUND"
}

$outDir = Split-Path -Parent $OutputPath
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}
$lines | Set-Content -Path $OutputPath -Encoding UTF8
Write-Output ("Saved preflight report to: {0}" -f $OutputPath)

if ($null -eq $unityFound) {
    Write-Warning "Unity Editor is not installed. See docs/BLOCKERS.md (BLOCKER-001)."
    exit 2
}
exit 0
