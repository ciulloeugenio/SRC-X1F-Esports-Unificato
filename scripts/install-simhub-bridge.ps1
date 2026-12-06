param([string]$SimHubPath = 'C:\Program Files (x86)\SimHub')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
if (Get-Process SimHubWPF -ErrorAction SilentlyContinue) { throw 'Chiudere SimHub prima di aggiornare il plugin.' }
if (-not (Test-Path -LiteralPath (Join-Path $SimHubPath 'SimHubWPF.exe'))) { throw 'Cartella SimHub non valida.' }
$sourcePath = Join-Path $projectRoot 'GUI\simhub\PedalHaptics.SimHub.dll'
$targetPath = Join-Path $SimHubPath 'PedalHaptics.SimHub.dll'
Copy-Item -LiteralPath $sourcePath -Destination $targetPath -Force
if ((Get-FileHash -LiteralPath $sourcePath).Hash -ne (Get-FileHash -LiteralPath $targetPath).Hash) { throw 'Verifica plugin non riuscita.' }
Write-Output 'Plugin copiato e verificato. Avviare SimHub e abilitare SRC Pedals ABS + Wheel Lock quando richiesto.'
