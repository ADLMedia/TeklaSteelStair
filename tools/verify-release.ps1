# Checks that dist\*.exe carries the payload built from the current sources, then writes SHA256SUMS.txt.
# A locked or forgotten dist file cannot be released unnoticed: every embedded C# file must match src\.
param([string]$DistDir = "")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if (-not $DistDir) { $DistDir = Join-Path $root "dist" }
Add-Type -AssemblyName System.IO.Compression

[xml]$props = Get-Content (Join-Path $root "Directory.Build.props")
$version = ($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)

function Get-StreamHashText([System.IO.Stream]$stream) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace("-", "") } finally { $sha.Dispose() }
}

$targets = @(
    @{ Exe = "StairInstaller.exe"; Project = "StairPlugin" },
    @{ Exe = "SteelStairProInstaller.exe"; Project = "StairProPlugin" }
)
$problems = @()
$sums = @()
foreach ($t in $targets) {
    $exe = Join-Path $DistDir $t.Exe
    if (-not (Test-Path $exe)) { $problems += "$($t.Exe): missing"; continue }

    $fileVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion
    if (-not $fileVersion.StartsWith($version)) { $problems += "$($t.Exe): version $fileVersion, expected $version" }

    $asm = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($exe))
    $resName = $asm.GetManifestResourceNames() | Where-Object { $_ -like "*Payload*.zip" } | Select-Object -First 1
    if (-not $resName) { $problems += "$($t.Exe): embedded payload not found"; continue }

    $embedded = @{}
    $dlls = 0
    $zip = New-Object System.IO.Compression.ZipArchive($asm.GetManifestResourceStream($resName))
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName.Replace("\", "/")
        if ($name -match "^TS[\d.]+/$($t.Project)\.dll$") { $dlls++ }
        if ($name -match "^source/$($t.Project)/(.+\.cs)$") {
            $key = $Matches[1]
            $s = $entry.Open()
            try { $embedded[$key] = Get-StreamHashText $s } finally { $s.Dispose() }
        }
    }
    $zip.Dispose()
    if ($dlls -ne 4) { $problems += "$($t.Exe): $dlls prebuilt plugin DLLs, expected 4" }

    $srcRoot = (Resolve-Path (Join-Path $root "src\$($t.Project)")).Path
    $sources = @(Get-ChildItem $srcRoot -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch "\\(bin|obj)\\" })
    foreach ($f in $sources) {
        $rel = $f.FullName.Substring($srcRoot.Length + 1).Replace("\", "/")
        $fs = [System.IO.File]::OpenRead($f.FullName)
        try { $hash = Get-StreamHashText $fs } finally { $fs.Dispose() }
        if ($embedded[$rel] -ne $hash) { $problems += "$($t.Exe): stale source $rel" }
    }
    if ($embedded.Count -ne $sources.Count) { $problems += "$($t.Exe): $($embedded.Count) embedded sources, repo has $($sources.Count)" }
    $sums += "$((Get-FileHash $exe -Algorithm SHA256).Hash.ToLower()) *$($t.Exe)"
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "  STALE  $_" -ForegroundColor Red }
    throw "Release check failed. Rebuild with build-all.ps1 and build-pro.ps1."
}
[System.IO.File]::WriteAllText((Join-Path $DistDir "SHA256SUMS.txt"), (($sums -join "`n") + "`n"))
Write-Host "OK: installers $version match the current sources" -ForegroundColor Green
$sums | ForEach-Object { Write-Host "  $_" }
