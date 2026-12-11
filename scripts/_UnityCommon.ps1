#Requires -Version 5.1
<#
.SYNOPSIS
    Resolves Unity Editor executable path from UNITY_EXE, Unity Hub config, or direct/standard install roots.
    Also configures workspace-local Temp directory (on D:) to avoid filling low-space system drives.
#>
function Initialize-WorkspaceTemp {
    param([string]$ProjectRoot)
    $localTemp = Join-Path $ProjectRoot "Temp\WinTemp"
    if (-not (Test-Path $localTemp)) {
        New-Item -ItemType Directory -Path $localTemp -Force | Out-Null
    }
    $env:TEMP = $localTemp
    $env:TMP = $localTemp
    # Ensure UnityLinker/IL2CPP has enough heap (2 GB cap prevents runaway commit while avoiding Linker OOM)
    if ([string]::IsNullOrWhiteSpace($env:DOTNET_GCHeapHardLimit)) {
        $env:DOTNET_GCHeapHardLimit = "0x80000000"
    }
}

function Invoke-UnityBatch {
    param(
        [Parameter(Mandatory=$true)][string]$UnityExe,
        [Parameter(Mandatory=$true)][string[]]$Arguments
    )
    $allArgs = @("-job-worker-count", "2") + $Arguments
    $quoted = @()
    foreach ($a in $allArgs) {
        if ($a -match '\s' -and -not ($a.StartsWith('"') -and $a.EndsWith('"'))) {
            $quoted += ('"' + $a + '"')
        } else {
            $quoted += $a
        }
    }
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $UnityExe
    $psi.Arguments = ($quoted -join ' ')
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $proc = [System.Diagnostics.Process]::Start($psi)
    $proc.WaitForExit()
    return $proc.ExitCode
}

function Get-UnitySearchRoots {
    $roots = New-Object System.Collections.Generic.List[string]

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

function Find-AllUnityEditors {
    $found = New-Object System.Collections.Generic.List[string]
    $roots = Get-UnitySearchRoots

    foreach ($r in $roots) {
        if (-not (Test-Path $r)) { continue }

        # Case A: Direct standalone install (<root>\Editor\Unity.exe)
        $directExe = Join-Path $r "Editor\Unity.exe"
        if ((Test-Path $directExe) -and (-not $found.Contains($directExe))) {
            $found.Add($directExe)
        }

        # Case B: Unity Hub versioned install (<root>\<version>\Editor\Unity.exe)
        Get-ChildItem $r -Directory -ErrorAction SilentlyContinue | ForEach-Object {
            $verExe = Join-Path $_.FullName "Editor\Unity.exe"
            if ((Test-Path $verExe) -and (-not $found.Contains($verExe))) {
                $found.Add($verExe)
            }
        }
    }

    # Case C: Unity Hub editors-v2.json registry
    $hubEditorsFile = Join-Path $env:APPDATA "UnityHub\editors-v2.json"
    if (Test-Path $hubEditorsFile) {
        try {
            $json = Get-Content $hubEditorsFile -Raw | ConvertFrom-Json
            if ($null -ne $json.data) {
                foreach ($ed in $json.data) {
                    if ($ed.location -and (Test-Path $ed.location) -and (-not $found.Contains($ed.location))) {
                        $found.Add($ed.location)
                    }
                }
            }
        } catch { }
    }

    return $found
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

    $all = Find-AllUnityEditors
    if ($all.Count -eq 0) {
        throw "Unity 6 LTS Editor not found. Install Unity 6 LTS into D:\unity with Android Build Support, or set `$env:UNITY_EXE."
    }

    # Prefer exact matching ProductVersion
    if (-not [string]::IsNullOrWhiteSpace($targetVersion)) {
        foreach ($exe in $all) {
            $pv = (Get-Item $exe).VersionInfo.ProductVersion
            if ($pv -like "$targetVersion*") {
                return $exe
            }
        }
    }

    # Prefer any Unity 6000.x
    foreach ($exe in $all) {
        $pv = (Get-Item $exe).VersionInfo.ProductVersion
        if ($pv -like "6000.*") {
            return $exe
        }
    }

    return $all[0]
}
