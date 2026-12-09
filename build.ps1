param(
    [switch]$RunTest
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $root "src"
$outExe = Join-Path $root "WoWChatTranslator.exe"
$stagingExe = Join-Path $root "WoWChatTranslator.staging.exe"
$iconFile = Join-Path $root "assets\app.ico"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "No se encontró csc.exe en $csc"
}

$winMeta = "C:\Windows\System32\WinMetadata"

$sources = @(
    (Join-Path $srcDir "Models.cs"),
    (Join-Path $srcDir "RaceTheme.cs"),
    (Join-Path $srcDir "ScreenOcrEngine.cs"),
    (Join-Path $srcDir "LineDeduplicator.cs"),
    (Join-Path $srcDir "WowGlossary.cs"),
    (Join-Path $srcDir "TranslatorService.cs"),
    (Join-Path $srcDir "TransparentChatControl.cs"),
    (Join-Path $srcDir "RegionSelectorForm.cs"),
    (Join-Path $srcDir "SettingsForm.cs"),
    (Join-Path $srcDir "OverlayForm.cs"),
    (Join-Path $srcDir "Program.cs")
)

$commonArgs = @(
    "/nologo",
    "/optimize+",
    "/platform:x64",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Net.Http.dll",
    "/r:System.Runtime.Serialization.dll",
    "/r:System.Runtime.dll",
    "/r:$winMeta\Windows.Foundation.winmd",
    "/r:$winMeta\Windows.Globalization.winmd",
    "/r:$winMeta\Windows.Graphics.winmd",
    "/r:$winMeta\Windows.Media.winmd",
    "/r:$winMeta\Windows.Storage.winmd"
)

if (Test-Path $iconFile) {
    $commonArgs += "/win32icon:$iconFile"
}

# Limpiar binarios viejos de actualizaciones previas si ya se cerraron
Get-ChildItem $root -Filter "WoWChatTranslator.old*.exe" -ErrorAction SilentlyContinue | ForEach-Object {
    try { Remove-Item $_.FullName -Force -ErrorAction Stop } catch {}
}

Write-Host "Compilando WoWChatTranslator.exe (nativo Windows, sin dependencias)..." -ForegroundColor Cyan
if (Test-Path $stagingExe) { Remove-Item $stagingExe -Force }
& $csc @commonArgs "/target:winexe" "/out:$stagingExe" @sources
if ($LASTEXITCODE -ne 0) {
    throw "Error de compilación (código $LASTEXITCODE)."
}

# Reemplazar el ejecutable (si el anterior sigue abierto, renombrarlo temporalmente en NTFS)
$replacedViaRename = $false
if (Test-Path $outExe) {
    try {
        Remove-Item $outExe -Force -ErrorAction Stop
    }
    catch {
        $oldName = Join-Path $root ("WoWChatTranslator.old." + (Get-Date -Format "HHmmss") + ".exe")
        Rename-Item $outExe $oldName -Force
        $replacedViaRename = $true
    }
}
Move-Item $stagingExe $outExe -Force

$sizeKb = [math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Compilación exitosa: $outExe ($sizeKb KB)" -ForegroundColor Green
if ($replacedViaRename) {
    Write-Host "Nota: había una instancia anterior abierta; ciérrala y abre WoWChatTranslator.exe para ver la nueva versión." -ForegroundColor Yellow
}

if ($RunTest) {
    $testExe = Join-Path $root "WoWChatTranslator_test.exe"
    Write-Host "Compilando y ejecutando self-test con OCR nativo real..." -ForegroundColor Cyan
    & $csc @commonArgs "/target:exe" "/out:$testExe" @sources
    if ($LASTEXITCODE -ne 0) {
        throw "Error compilando test runner."
    }
    try {
        & $testExe --selftest
        if ($LASTEXITCODE -ne 0) {
            throw "Self-test falló con código $LASTEXITCODE"
        }
    }
    finally {
        if (Test-Path $testExe) { Remove-Item $testExe -Force }
    }
}
