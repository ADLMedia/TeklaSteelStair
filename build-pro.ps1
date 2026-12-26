$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"
$env:DOTNET_MULTILEVEL_LOOKUP = "0"
$dotnet = "$env:DOTNET_ROOT\dotnet.exe"

# Stop before building if the previous installer is open/locked
$oldExe = "$root\dist\SteelStairProInstaller.exe"
if (Test-Path $oldExe) { Remove-Item $oldExe -Force }

Write-Host "=== 1) Running StairCore unit tests ==="
& $dotnet test "$root\tests\StairCore.Tests\StairCore.Tests.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Unit tests failed" }

Write-Host "=== 2) Building StairProPlugin for Tekla 19.0, 2023.0, 2025.0, 2026.0 ==="
foreach ($ver in @("19.0", "2023.0", "2025.0", "2026.0")) {
    Write-Host " -> Building TS$ver..."
    & $dotnet build "$root\src\StairProPlugin\StairProPlugin.csproj" -c Release -p:TeklaVersion=$ver
    if ($LASTEXITCODE -ne 0) { throw "Build failed for TS$ver" }
}

Write-Host "=== 3) Staging PayloadPro.zip ==="
$stage = Join-Path $env:TEMP ("SteelStairPro_Stage_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $stage | Out-Null
try {
    foreach ($ver in @("19.0", "2023.0", "2025.0", "2026.0")) {
        $dst = Join-Path $stage "TS$ver"
        New-Item -ItemType Directory -Force -Path $dst | Out-Null
        Copy-Item "$root\src\StairProPlugin\bin\Release\TS$ver\StairProPlugin.dll" $dst
        Copy-Item "$root\src\StairProPlugin\bin\Release\TS$ver\StairProCore.dll" $dst
    }

    # Core DLLs for DynamicPluginBuilder
    New-Item -ItemType Directory -Force -Path "$stage\core_net40" | Out-Null
    Copy-Item "$root\src\StairProPlugin\bin\Release\TS19.0\StairProCore.dll" "$stage\core_net40\StairProCore.dll"
    New-Item -ItemType Directory -Force -Path "$stage\core_net48" | Out-Null
    Copy-Item "$root\src\StairProPlugin\bin\Release\TS2026.0\StairProCore.dll" "$stage\core_net48\StairProCore.dll"

    # C# sources + PNG resources for DynamicPluginBuilder (intermediate Tekla versions)
    $srcDst = Join-Path $stage "source\StairProPlugin"
    New-Item -ItemType Directory -Force -Path $srcDst | Out-Null
    Get-ChildItem "$root\src\StairProPlugin" -Recurse -Filter "*.cs" | Where-Object {
        $_.FullName -notmatch "\\(bin|obj)\\"
    } | ForEach-Object {
        $rel = $_.FullName.Substring("$root\src\StairProPlugin\".Length)
        $targetPath = Join-Path $srcDst $rel
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $targetPath) | Out-Null
        Copy-Item $_.FullName $targetPath
    }

    New-Item -ItemType Directory -Force -Path "$stage\source\Resources\Icons" | Out-Null
    Copy-Item "$root\src\StairProPlugin\UI\Resources\Icons\*.png" "$stage\source\Resources\Icons\"
    New-Item -ItemType Directory -Force -Path "$stage\source\Resources\Schematics" | Out-Null
    Copy-Item "$root\src\StairProPlugin\UI\Resources\Schematics\*.png" "$stage\source\Resources\Schematics\"

    # Common localization & catalog icon
    New-Item -ItemType Directory -Force -Path "$stage\common" | Out-Null
    Copy-Item "$root\src\StairProPlugin\Localization\SteelStairPro.ail" "$stage\common\SteelStairPro.ail"
    Copy-Item "$root\src\StairProPlugin\Localization\SteelRailing.ail" "$stage\common\SteelRailing.ail"
    Copy-Item "$root\assets\catalog\et_element_SteelStairPro.bmp" "$stage\common\et_element_SteelStairPro.bmp"
    Copy-Item "$root\assets\catalog\et_element_SteelRailing.bmp" "$stage\common\et_element_SteelRailing.bmp"

    $payloadZip = "$root\src\StairProInstaller\PayloadPro.zip"
    if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $payloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
}

Write-Host "=== 4) Building SteelStairProInstaller.exe ==="
& $dotnet build "$root\src\StairProInstaller\StairProInstaller.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Installer build failed" }

New-Item -ItemType Directory -Force -Path "$root\dist" | Out-Null
Copy-Item "$root\src\StairProInstaller\bin\Release\net48\SteelStairProInstaller.exe" "$root\dist\SteelStairProInstaller.exe" -Force
Write-Host "DONE -> $root\dist\SteelStairProInstaller.exe"
