# Tek komutla tum projeyi derle, test et, 4 Tekla surumu paketle ve tek dosya StairInstaller.exe uret
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$dotnet = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }
$env:DOTNET_ROOT = Split-Path -Parent $dotnet
$env:DOTNET_MULTILEVEL_LOOKUP = "0"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

# Eski kurulum dosyasi acik/kilitliyse derlemeye baslamadan dur
$oldExe = Join-Path $root "dist\StairInstaller.exe"
if (Test-Path $oldExe) { Remove-Item $oldExe -Force }

Write-Host "=== 1. CAD Gorsellerini Uret ===" -ForegroundColor Cyan
$env:PYTHONIOENCODING = "utf-8"
python tools\generate_assets.py

Write-Host "=== 2. StairCore Birim Testleri ===" -ForegroundColor Cyan
& $dotnet test tests\StairCore.Tests\StairCore.Tests.csproj --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw "Tests failed!" }

Write-Host "=== 3. StairPlugin 4 Tekla Surumu Derlemesi (19.0, 2023.0, 2025.0, 2026.0) ===" -ForegroundColor Cyan
$stageDir = Join-Path $root "dist\_payload_stage"
if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $stageDir "common") | Out-Null
Copy-Item "assets\catalog\et_element_SteelStair.bmp" (Join-Path $stageDir "common\") -Force
Copy-Item "src\StairPlugin\Localization\SteelStair.ail" (Join-Path $stageDir "common\") -Force

foreach ($ver in @("19.0", "2023.0", "2025.0", "2026.0")) {
    Write-Host "  -> Building TS$ver..."
    & $dotnet build src\StairPlugin\StairPlugin.csproj -c Release -p:TeklaVersion=$ver --no-incremental --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw "Build failed for Tekla $ver!" }
    $verStage = Join-Path $stageDir "TS$ver"
    New-Item -ItemType Directory -Force -Path $verStage | Out-Null
    Copy-Item "src\StairPlugin\bin\Release\TS$ver\StairPlugin.dll" $verStage -Force
    Copy-Item "src\StairPlugin\bin\Release\TS$ver\StairCore.dll" $verStage -Force
}

Write-Host "=== 3b. Ara Surumler (v19.1..2027+) Icin Kaynak + Core Paketleme ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path (Join-Path $stageDir "core_net40") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $stageDir "core_net48") | Out-Null
Copy-Item "src\StairCore\bin\Release\net40\StairCore.dll" (Join-Path $stageDir "core_net40\") -Force
Copy-Item "src\StairCore\bin\Release\net48\StairCore.dll" (Join-Path $stageDir "core_net48\") -Force

$srcStage = Join-Path $stageDir "source\StairPlugin"
New-Item -ItemType Directory -Force -Path $srcStage | Out-Null
Get-ChildItem "src\StairPlugin" -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch "\\obj\\|\\bin\\" } | ForEach-Object {
    $rel = $_.FullName.Substring((Resolve-Path "src\StairPlugin").Path.Length + 1)
    $dst = Join-Path $srcStage $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dst -Parent) | Out-Null
    Copy-Item $_.FullName $dst -Force
}
$resIconsDst = Join-Path $stageDir "source\Resources\Icons"
$resSchDst = Join-Path $stageDir "source\Resources\Schematics"
New-Item -ItemType Directory -Force -Path $resIconsDst | Out-Null
New-Item -ItemType Directory -Force -Path $resSchDst | Out-Null
Copy-Item "src\StairPlugin\UI\Resources\Icons\*.png" $resIconsDst -Force
Copy-Item "src\StairPlugin\UI\Resources\Schematics\*.png" $resSchDst -Force

Write-Host "=== 4. Payload.zip Paketle & StairInstaller.exe Derle ===" -ForegroundColor Cyan
$payloadZip = Join-Path $root "src\StairInstaller\Payload.zip"
if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }
Compress-Archive -Path "$stageDir\*" -DestinationPath $payloadZip -Force

& $dotnet build src\StairInstaller\StairInstaller.csproj -c Release --no-incremental --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw "StairInstaller build failed!" }

$distDir = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $distDir | Out-Null
Copy-Item "src\StairInstaller\bin\Release\net48\StairInstaller.exe" (Join-Path $distDir "StairInstaller.exe") -Force
Remove-Item $stageDir -Recurse -Force

Write-Host "=== TAMAMLANDI ===" -ForegroundColor Green
Get-Item (Join-Path $distDir "StairInstaller.exe") | Select-Object FullName, Length, LastWriteTime
