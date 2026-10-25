<#
.SYNOPSIS
    Script di Pubblicazione e Configurazione Automatica IIS per LazioMover (.NET 10 + SQLite)
.DESCRIPTION
    1. Esegue dotnet publish -c Release
    2. Crea l'Application Pool su IIS impostato su "No Managed Code"
    3. Configura i permessi ACL (Lettura/Scrittura) per IIS AppPool\LazioMoverPool sul database SQLite (laziomover.db + file WAL)
    4. Registra il sito su IIS
#>

param(
    [string]$AppPoolName = "LazioMoverPool",
    [string]$SiteName = "LazioMover",
    [string]$PublishDir = "C:\inetpub\wwwroot\LazioMover",
    [int]$Port = 5078
)

$ErrorActionPreference = "Stop"

Write-Host "=== 1. Compilazione e Publish .NET 10 (Release) ===" -ForegroundColor Cyan
dotnet publish .\LazioMover.csproj -c Release -o $PublishDir

Import-Module WebAdministration

Write-Host "=== 2. Configurazione Application Pool IIS (No Managed Code) ===" -ForegroundColor Cyan
if (!(Test-Path "IIS:\AppPools\$AppPoolName")) {
    New-WebAppPool -Name $AppPoolName
}
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name "startMode" -Value "AlwaysRunning"

Write-Host "=== 3. Assegnazione Permessi Scrittura SQLite per IIS AppPool\$AppPoolName ===" -ForegroundColor Cyan
$Identity = "IIS AppPool\$AppPoolName"
icacls $PublishDir /grant "${Identity}:(OI)(CI)(M)" /T

Write-Host "=== 4. Creazione Sito Web su IIS (Porta $Port) ===" -ForegroundColor Cyan
if (!(Test-Path "IIS:\Sites\$SiteName")) {
    New-Website -Name $SiteName -Port $Port -PhysicalPath $PublishDir -ApplicationPool $AppPoolName
} else {
    Set-ItemProperty "IIS:\Sites\$SiteName" -Name "physicalPath" -Value $PublishDir
    Set-ItemProperty "IIS:\Sites\$SiteName" -Name "applicationPool" -Value $AppPoolName
}

Start-WebAppPool -Name $AppPoolName
Start-Website -Name $SiteName

Write-Host "Deploy completato! LazioMover attivo su http://localhost:$Port" -ForegroundColor Green

