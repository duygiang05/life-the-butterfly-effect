#Requires -Version 5.1
<#
.SYNOPSIS
    Resolves Unity Editor executable path from UNITY_EXE or standard Hub install roots.
#>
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

    $roots = @(
        "D:\Unity\Hub\Editor",
        "D:\Program Files\Unity\Hub\Editor",
        "C:\Program Files\Unity\Hub\Editor",
        "C:\Program Files\Unity\Editor"
    )

    # First try exact matching version
    if (-not [string]::IsNullOrWhiteSpace($targetVersion)) {
        foreach ($r in $roots) {
            $exact = Join-Path $r "$targetVersion\Editor\Unity.exe"
            if (Test-Path $exact) { return $exact }
        }
    }

    # Otherwise fall back to newest installed Unity 6000.x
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

    throw "Unity 6 LTS Editor not found. Install Unity 6 LTS via Unity Hub (recommended on D:\Unity\Hub\Editor) with Android Build Support, or set `$env:UNITY_EXE."
}
