param(
    [switch]$SkipApplicationBuild,
    [switch]$TestBuild,
    [string]$CompilerPath = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    if(-not $SkipApplicationBuild){ & "$PSScriptRoot\build.ps1" -Publish -Test }
    if(-not (Test-Path -LiteralPath $CompilerPath)){$CompilerPath=Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'}
    if(-not (Test-Path -LiteralPath $CompilerPath)){throw 'Compilatore Inno Setup 6 non trovato.'}
    [xml]$project=Get-Content gui_csharp/src/PedalCalibrator3Axis.csproj -Raw
    $version=[string]$project.Project.PropertyGroup.Version
    $manifest=Get-Content Firmware/manifest.json -Raw|ConvertFrom-Json
    if($manifest.version -ne $version){throw 'Versione firmware diversa dalla GUI.'}
    foreach($board in @('LeonardoNano','LeonardoDual','Nano','GrayD10','MotorLeonardo')){
        if((Get-FileHash -LiteralPath "Firmware/$board.hex").Hash -ne $manifest.firmware.("$board.hex")){throw "Firmware $board modificato dopo la compilazione."}
    }
    $exe=Get-Item GUI/SRC_X1F_ESPORTS.exe
    if($exe.VersionInfo.FileVersion -ne "$version.0"){throw 'Versione eseguibile non corrispondente.'}
    if($TestBuild){
        $qa=Join-Path $projectRoot 'artifacts/installer-qa'
        New-Item -ItemType Directory -Force $qa|Out-Null
        & $CompilerPath "/DAppVersion=$version" /DInstallerTestBuild=1 "/O$qa" /FSetup-QA installer/src/setup.iss
        if($LASTEXITCODE){throw 'Compilazione installer QA fallita.'}
    } else {
        & $CompilerPath "/DAppVersion=$version" installer/src/setup.iss
        if($LASTEXITCODE){throw 'Compilazione installer fallita.'}
        $setupPath="bin/SRC-X1F-ESPORTS-Unificato-$version-Setup.exe"
        $entries=@('GUI/SRC_X1F_ESPORTS.exe','GUI/simhub/PedalHaptics.SimHub.dll','Firmware/LeonardoNano.hex','Firmware/LeonardoDual.hex','Firmware/Nano.hex','Firmware/GrayD10.hex','Firmware/MotorLeonardo.hex',$setupPath)|ForEach-Object{
            [ordered]@{path=$_;bytes=(Get-Item -LiteralPath $_).Length;sha256=(Get-FileHash -LiteralPath $_).Hash}
        }
        [ordered]@{version=$version;product='SRC-X1F ESPORTS Unificato';files=@($entries)}|ConvertTo-Json -Depth 5|Set-Content bin/installer-manifest.json -Encoding utf8
        Get-FileHash -LiteralPath $setupPath
    }
} finally {Pop-Location}
