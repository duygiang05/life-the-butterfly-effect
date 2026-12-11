#Requires -Version 5.1
<#
.SYNOPSIS
    Compiles and runs all Pure C# Domain, Application, Infrastructure, and Catalog tests
    using Windows .NET Framework csc.exe (zero Unity dependency).
#>
[CmdletBinding()]
param(
    [string]$ReportPath = ""
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) {
    throw "C# compiler not found at $cscPath"
}

if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath = Join-Path $ProjectRoot "docs\evidence\M0\domain-tests.xml"
}

$outDir = Join-Path $ProjectRoot "Temp\DomainTestBuild"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exePath = Join-Path $outDir "LifeDomainTestRunner.exe"
$compileLog = Join-Path $outDir "compile.log"

$sourceRoots = @(
    (Join-Path $ProjectRoot "Assets\_Life\Runtime\Domain"),
    (Join-Path $ProjectRoot "Assets\_Life\Runtime\Application"),
    (Join-Path $ProjectRoot "Assets\_Life\Runtime\Infrastructure"),
    (Join-Path $ProjectRoot "tests\StandaloneRunner")
)

$csFiles = New-Object System.Collections.Generic.List[string]
foreach ($root in $sourceRoots) {
    if (Test-Path $root) {
        Get-ChildItem -Path $root -Filter "*.cs" -Recurse | ForEach-Object {
            $csFiles.Add($_.FullName)
        }
    }
}

if ($csFiles.Count -eq 0) {
    throw "No C# source files found to compile."
}

Write-Output ("==> Compiling {0} C# source files with csc.exe..." -f $csFiles.Count)
$rspFile = Join-Path $outDir "sources.rsp"
$rspLines = New-Object System.Collections.Generic.List[string]
$rspLines.Add("/nologo")
$rspLines.Add("/target:exe")
$rspLines.Add("/out:`"$exePath`"")
$rspLines.Add("/define:LIFE_STANDALONE_TESTS")
$rspLines.Add("/warn:4")
$rspLines.Add("/r:System.dll")
$rspLines.Add("/r:System.Core.dll")
$rspLines.Add("/r:System.Xml.dll")
foreach ($f in $csFiles) {
    $rspLines.Add("`"$f`"")
}
$rspLines | Set-Content -Path $rspFile -Encoding UTF8

$compileOut = & $cscPath "@$rspFile" 2>&1
$compileExit = $LASTEXITCODE
$compileOut | Set-Content -Path $compileLog -Encoding UTF8
if ($compileExit -ne 0) {
    $compileOut | ForEach-Object { Write-Output $_ }
    throw ("Domain C# compilation failed with exit code {0}. See {1}" -f $compileExit, $compileLog)
}
Write-Output ("    Compilation SUCCEEDED (0 errors). Binary: {0}" -f $exePath)

$repDir = Split-Path -Parent $ReportPath
New-Item -ItemType Directory -Path $repDir -Force | Out-Null

$catalogDir = Join-Path $ProjectRoot "Assets\StreamingAssets\LifeCatalog"
Write-Output "==> Running LifeDomainTestRunner..."
& $exePath --catalog "$catalogDir" --xml "$ReportPath"
$runExit = $LASTEXITCODE
if ($runExit -ne 0) {
    throw ("LifeDomainTestRunner failed with exit code {0}." -f $runExit)
}

Write-Output ("PASS: Domain & Catalog tests completed. XML report: {0}" -f $ReportPath)
exit 0
