$ErrorActionPreference = 'Stop'

# .NET 10 SDK eleresi ut beallitasa, ha a felhasznaloi mappaban van telepitve
$userDotnet = Join-Path $env:USERPROFILE ".dotnet"
if (Test-Path (Join-Path $userDotnet "dotnet.exe")) {
    $env:DOTNET_ROOT = $userDotnet
    $env:PATH = "$userDotnet;$env:PATH"
}

$rootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $rootDir

Write-Host "=== AutoWorkshop (.NET 10) gyorsindito ===" -ForegroundColor Cyan

# SDK ellenorzes
try {
    $sdkVersion = (& dotnet --version).Trim()
    Write-Host "Hasznalt .NET SDK: $sdkVersion" -ForegroundColor Green
}
catch {
    Write-Host "HIBA: Nem talalhato .NET SDK. Telepitsd a .NET 10 SDK-t vagy allitsd be a DOTNET_ROOT valtozot!" -ForegroundColor Red
    exit 1
}

# Portok ellenorzese
foreach ($port in @(5150, 5250)) {
    $inUse = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    if ($inUse) {
        Write-Host "FIGYELEM: A(z) $port port mar foglalt! Ha az alkalmazas mar fut, zard be elobb." -ForegroundColor Yellow
    }
}

Write-Host "Solution forditasa..." -ForegroundColor Cyan
& dotnet build AutoWorkshop.slnx
if ($LASTEXITCODE -ne 0) {
    Write-Host "HIBA: A forditas sikertelen volt." -ForegroundColor Red
    exit $LASTEXITCODE
}

$apiDir = Join-Path $rootDir "AutoWorkshop.Api"
$webDir = Join-Path $rootDir "AutoWorkshop.Web"
$dotnetExe = (Get-Command dotnet).Source

$apiProc = $null
$webProc = $null

try {
    Write-Host "AutoWorkshop.Api inditasa (http://localhost:5150)..." -ForegroundColor Cyan
    $apiProc = Start-Process -FilePath $dotnetExe `
        -ArgumentList "run --no-build --launch-profile http" `
        -WorkingDirectory $apiDir `
        -PassThru

    Start-Sleep -Seconds 2

    Write-Host "AutoWorkshop.Web inditasa (http://localhost:5250)..." -ForegroundColor Cyan
    $webProc = Start-Process -FilePath $dotnetExe `
        -ArgumentList "run --no-build --launch-profile http" `
        -WorkingDirectory $webDir `
        -PassThru

    Write-Host ""
    Write-Host "Az alkalmazas elindult!" -ForegroundColor Green
    Write-Host "  - Webes felulet : http://localhost:5250" -ForegroundColor White
    Write-Host "  - REST API      : http://localhost:5150" -ForegroundColor White
    Write-Host "  - Swagger UI    : http://localhost:5150/swagger" -ForegroundColor White
    Write-Host ""
    Read-Host "Nyomj Entert mindket szerver leallitasahoz"
}
finally {
    Write-Host "Szerverek leallitasa..." -ForegroundColor Yellow
    if ($webProc -and -not $webProc.HasExited) {
        Stop-Process -Id $webProc.Id -Force -ErrorAction SilentlyContinue
    }
    if ($apiProc -and -not $apiProc.HasExited) {
        Stop-Process -Id $apiProc.Id -Force -ErrorAction SilentlyContinue
    }
    Write-Host "Kesz, minden szerver leallt." -ForegroundColor Green
}
