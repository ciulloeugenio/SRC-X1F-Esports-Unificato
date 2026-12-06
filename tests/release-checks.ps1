$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    $firmware=Get-Content Firmware/manifest.json -Raw|ConvertFrom-Json
    foreach($image in @('GrayD10.hex','LeonardoNano.hex','LeonardoDual.hex','Nano.hex','MotorLeonardo.hex')){
        if((Get-FileHash -LiteralPath "Firmware/$image" -Algorithm SHA256).Hash -ne $firmware.firmware.$image){throw "Firmware differente: $image"}
    }
    $release=Get-Content bin/installer-manifest.json -Raw|ConvertFrom-Json
    foreach($entry in $release.files){if((Get-FileHash -LiteralPath $entry.path -Algorithm SHA256).Hash -ne $entry.sha256){throw "Pacchetto differente: $($entry.path)"}}
    $hardware=Get-Content hardware/manifest.json -Raw|ConvertFrom-Json
    foreach($entry in $hardware){if((Get-FileHash -LiteralPath (Join-Path hardware $entry.file) -Algorithm SHA256).Hash -ne $entry.sha256){throw "Schema differente: $($entry.file)"}}
    $archive=Get-Content docs/archive-verification.json -Raw|ConvertFrom-Json
    if(-not $archive.AllHashesMatch -or $archive.VerifiedFiles -ne 2233){throw 'Archivio non verificato'}
    if((Get-Item GUI/SRC_X1F_ESPORTS.exe).VersionInfo.FileVersion -ne '4.1.0.0'){throw 'Versione eseguibile diversa'}
    Write-Output 'PASS: firmware, eseguibile, installer, schematici e archivio verificati.'
} finally {Pop-Location}
