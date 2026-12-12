<#
.SYNOPSIS
    Publishes a built Android APK + SHA-256 checksum to GitHub Releases on duygiang05/life-the-butterfly-effect
    so all installed phones automatically detect and install the update directly in-app (zero USB cable needed!).
.EXAMPLE
    $env:GITHUB_TOKEN = "ghp_..."
    .\scripts\Publish-GitHubRelease.ps1 -Tag "v1.0.2" -Title "LIFE v1.0.2" -Notes "Cải tiến đồ họa và sự kiện mới."
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Tag,
    [string]$Title = "",
    [string]$Notes = "Cập nhật phiên bản mới cho LIFE — The Butterfly Effect.",
    [string]$ApkPath = "",
    [string]$Repo = "duygiang05/life-the-butterfly-effect"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($ApkPath)) {
    $ApkPath = Join-Path $ProjectRoot "Builds\Android\LIFE-Android-debug.apk"
}
if (-not (Test-Path $ApkPath)) {
    throw "APK not found at $ApkPath. Run .\scripts\Build-Android.ps1 first."
}
if ([string]::IsNullOrWhiteSpace($Title)) {
    $Title = "LIFE — The Butterfly Effect $Tag"
}

$token = $env:GITHUB_TOKEN
if ([string]::IsNullOrWhiteSpace($token)) {
    throw "Set `$env:GITHUB_TOKEN (GitHub Personal Access Token with repo/contents:write scope) before publishing a release."
}

$headers = @{
    "Authorization" = "Bearer $token"
    "Accept"        = "application/vnd.github+json"
    "User-Agent"    = "LIFE-Release-Publisher"
}

$bodyObj = @{
    tag_name         = $Tag
    target_commitish = "main"
    name             = $Title
    body             = $Notes
    draft            = $false
    prerelease       = $false
} | ConvertTo-Json -Depth 4

Write-Host "==> Creating GitHub Release $Tag on $Repo..." -ForegroundColor Cyan
$release = Invoke-RestMethod -Method Post -Uri "https://api.github.com/repos/$Repo/releases" -Headers $headers -Body ([System.Text.Encoding]::UTF8.GetBytes($bodyObj)) -ContentType "application/json; charset=utf-8"

$uploadBase = ($release.upload_url -replace '\{\?name,label\}$', '')
$apkName = "LIFE-Android-$Tag.apk"
Write-Host "==> Uploading $apkName..." -ForegroundColor Cyan
Invoke-RestMethod -Method Post -Uri "${uploadBase}?name=$apkName" -Headers $headers -InFile $ApkPath -ContentType "application/vnd.android.package-archive" | Out-Null

$shaPath = "$ApkPath.sha256"
if (Test-Path $shaPath) {
    $shaName = "$apkName.sha256"
    Write-Host "==> Uploading $shaName..." -ForegroundColor Cyan
    Invoke-RestMethod -Method Post -Uri "${uploadBase}?name=$shaName" -Headers $headers -InFile $shaPath -ContentType "text/plain" | Out-Null
}

Write-Host "RELEASE PUBLISHED: $($release.html_url)" -ForegroundColor Green
Write-Host "Players' phones will automatically detect $Tag on next launch!" -ForegroundColor Green
