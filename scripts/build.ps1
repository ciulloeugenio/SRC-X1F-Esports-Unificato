param([switch]$Publish,[switch]$Test)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    $cli=(Get-Command arduino-cli -ErrorAction Stop).Source
    $targets=@(
        @{Name='LeonardoNano';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra='-DX1F_FAMILY=2';Product='SRC-X1F ESPORTS';Pid='0x8067'},
        @{Name='LeonardoDual';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra='-DX1F_FAMILY=3';Product='SRC-X1F ESPORTS';Pid='0x8067'},
        @{Name='GrayD10';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra='-DX1F_GRAY=1 -DX1F_MOTOR_PIN=10';Product='SRC-X1F ESPORTS';Pid='0x8067'},
        @{Name='Nano';Sketch='MotorController';Fqbn='arduino:avr:nano:cpu=atmega328';Extra='';Product='';Pid=''},
        @{Name='MotorLeonardo';Sketch='MotorController';Fqbn='arduino:avr:leonardo';Extra='';Product='SRC-X1F MOTOR';Pid='0x8068'}
    )
    foreach($target in $targets) {
        $arguments=@('compile','--clean','--fqbn',$target.Fqbn,'--output-dir',"artifacts/firmware/$($target.Name)")
        if($target.Product){$arguments+=@('--build-property','build.vid=0x2371','--build-property',"build.pid=$($target.Pid)",'--build-property',('build.usb_product="'+$target.Product+'"'),'--build-property','build.usb_manufacturer="SRC"')}
        if($target.Extra){$arguments+=@('--build-property',('compiler.cpp.extra_flags='+$target.Extra))}
        $arguments+=$target.Sketch
        & $cli @arguments
        if($LASTEXITCODE){throw "Compilazione $($target.Name) fallita"}
        Copy-Item "artifacts/firmware/$($target.Name)/$($target.Sketch).ino.hex" "Firmware/$($target.Name).hex" -Force
    }
    dotnet build gui_csharp/src/PedalCalibrator3Axis.csproj -c Release --nologo
    if($LASTEXITCODE){throw 'Compilazione GUI fallita'}
    if($Test){
        cmd /c tests\run-firmware.cmd
        if($LASTEXITCODE){throw 'Test firmware falliti'}
        dotnet run --project tests/IntegrationTests.csproj -c Release -- --offline
        if($LASTEXITCODE){throw 'Test integrazione falliti'}
    }
    if($Publish){
        dotnet publish gui_csharp/src/PedalCalibrator3Axis.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o GUI
        if($LASTEXITCODE){throw 'Pubblicazione fallita'}
        dotnet build simhub_bridge/src/PedalHaptics.SimHub.csproj -c Release --nologo
        if($LASTEXITCODE){throw 'Bridge fallito'}
        New-Item -ItemType Directory -Force GUI/simhub | Out-Null
        Copy-Item artifacts/build/PedalHaptics.SimHub/Release/net48/PedalHaptics.SimHub.dll GUI/simhub -Force
    }
    $hashes=[ordered]@{}
    Get-ChildItem Firmware/*.hex | ForEach-Object {$hashes[$_.Name]=(Get-FileHash $_.FullName -Algorithm SHA256).Hash}
    @{version='4.3.0';hardwareTested=$false;firmware=$hashes;controllerIdentities=@(@{image='GrayD10.hex';family='V1';role='HID';version='1.0'},@{image='LeonardoNano.hex';family='V2';role='HID';version='1.0'},@{image='Nano.hex';family='V2';role='MOTOR';version='1.0'},@{image='LeonardoDual.hex';family='V3';role='HID';version='1.0'},@{image='MotorLeonardo.hex';family='V3';role='MOTOR';version='1.0'})}|ConvertTo-Json -Depth 5|Set-Content Firmware/manifest.json -Encoding utf8
} finally {Pop-Location}