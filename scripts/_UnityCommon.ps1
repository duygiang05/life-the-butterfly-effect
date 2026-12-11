#Requires -Version 5.1
<#
.SYNOPSIS
    Resolves Unity Editor executable path from UNITY_EXE, Unity Hub config, or standard install roots.
#>
function Get-UnitySearchRoots {
    $roots = New-Object System.Collections.Generic.List[string]

    # Check Unity Hub configured secondary install path (e.g. D:\unity)
    $secPathFile = Join-Path $env:APPDATA "UnityHub\secondaryInstallPath.json"
    if (Test-Path $secPathFile) {
        try {
            $raw = (Get-Content $secPathFile -Raw).Trim().Trim('"')
            $parsed = $raw -replace '\\\\', '\'
            if (-not [string]::IsNullOrWhiteSpace($parsed) -and (Test-Path $parsed)) {
                $roots.Add($parsed)
            }
        } catch { }
    }

    foreach ($r in @(
        "D:\unity",
        "D:\Unity\Hub\Editor",
        "D:\Program Files\Unity\Hub\Editor",
        "C:\Program Files\Unity\Hub\Editor",
        "C:\Program Files\Unity\Editor"
    )) {
        if ((Test-Path $r) -and (-not $roots.Contains($r))) {
            $roots.Add($r)
        }
    }
    return $roots
}

function Resolve-UnityExe {
    param([string]$ProjectRoot)

    if (-not [string]::IsNullOrWhiteSpace($env:UNITY_EXE) -and (Test-Path $env:UNITY_EXE)) {
        return $env:UNITY_EXE
    }

    $targetVersion = $null
    $pvPath = Join-Path $ProjectRoot "ProjectSettings\ProjectVersion.txt"
    if (Test-Path $pvPath) {
        $match = Select-String -Path $pvPath -Pattern 'm_EditorVersion:\s*(\S+)' | Select-Object -First 1
        if ($null -ne $match) {
            $targetVersion = $match.Matches[0].Groups[1].Value
        }
    }

    $roots = Get-UnitySearchRoots

    # 1. Exact matching version
    if (-not [string]::IsNullOrWhiteSpace($targetVersion)) {
        foreach ($r in $roots) {
            $exact = Join-Path $r "$targetVersion\Editor\Unity.exe"
            if (Test-Path $exact) { return $exact }
        }
    }

    # 2. Check Unity Hub editors-v2.json registry
    $hubEditorsFile = Join-Path $env:APPDATA "UnityHub\editors-v2.json"
    if (Test-Path $hubEditorsFile) {
        try {
            $json = Get-Content $hubEditorsFile -Raw | ConvertFrom-Json
            if ($null -ne $json.data) {
                foreach ($ed in $json.data) {
                    if ($ed.location -and (Test-Path $ed.location)) {
                        return $ed.location
                    }
                }
            }
        } catch { }
    }

    # 3. Fallback to newest installed Unity 6000.x in any search root
    $candidates = @()
    foreach ($r in $roots) {
        if (Test-Path $r) {
            Get-ChildItem $r -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like "6000.*" } | ForEach-Object {
                $exe = Join-Path $_.FullName "Editor\Unity.exe"
                if (Test-Path $exe) { $candidates += $exe }
            }
        }
    }

    if ($candidates.Count -gt 0) {
        return ($candidates | Sort-Object -Descending | Select-Object -First 1)
    }

    throw "Unity 6 LTS Editor not found. Install Unity 6 LTS via Unity Hub into D:\unity with Android Build Support, or set `$env:UNITY_EXE."
}
