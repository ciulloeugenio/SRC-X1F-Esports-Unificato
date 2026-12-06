from pathlib import Path
r=Path('SRC-X1F_Unificato')
def edit(rel,a,b):
 p=r/rel;s=p.read_text(encoding='utf-8-sig');assert a in s,(rel,a[:60]);p.write_text(s.replace(a,b),encoding='utf-8')
edit('gui_csharp/src/Services/BoardProfile.cs','"Grigia · A0/A1 · motore D10"','"V1-1.0 · Grigia"')
edit('gui_csharp/src/Services/BoardProfile.cs','"Nano + Leonardo",false,false,"Leonardo.hex"','"V2-1.0 · Nano + Leonardo",false,false,"LeonardoNano.hex"')
edit('gui_csharp/src/Services/BoardProfile.cs','"Leonardo + Leonardo",false,true,"Leonardo.hex"','"V3-1.0 · Leonardo + Leonardo",false,true,"LeonardoDual.hex"')
edit('gui_csharp/src/Services/BoardProfile.cs','public int MotorPin =>','public int Family => Gray?1:DualLeonardo?3:2;\n    public string ReleaseLabel => $"V{Family}-1.0";\n    public int MotorPin =>')
# Firmware family is selected at build time; no differences in pedal acquisition.
edit('SRC_Pedaliera/pinout.h','#define ADS_ADDRESS 0x48','''#ifndef X1F_FAMILY
#if X1F_GRAY
#define X1F_FAMILY 1
#else
#define X1F_FAMILY 2
#endif
#endif
#if (X1F_GRAY && X1F_FAMILY != 1) || (!X1F_GRAY && X1F_FAMILY != 2 && X1F_FAMILY != 3)
#error Invalid X1F hardware family
#endif
#define ADS_ADDRESS 0x48''')
edit('SRC_Pedaliera/Protocol.h','FIRMWARE_VERSION_MAJOR 4','FIRMWARE_VERSION_MAJOR 1')
edit('SRC_Pedaliera/Protocol.h','FIRMWARE_VERSION_PATCH 1','FIRMWARE_VERSION_PATCH 0')
edit('SRC_Pedaliera/SRC_Pedaliera.ino','(cmd==0x0D && len==0)||','(cmd==0x0E && len==0)||(cmd==0x0D && len==0)||')
edit('SRC_Pedaliera/SRC_Pedaliera.ino','else if(cmd==0x0D){','''else if(cmd==0x0E){
#if X1F_FAMILY == 1
    const char identity[]="SRC_BOARD:V1-1.0,HID,D10,0";
#elif X1F_FAMILY == 2
    const char identity[]="SRC_BOARD:V2-1.0,HID,D0,0";
#else
    const char identity[]="SRC_BOARD:V3-1.0,HID,D0,0";
#endif
    sendPacket(cmd,(const uint8_t*)identity,sizeof(identity)-1);
  }
  else if(cmd==0x0D){''')
edit('MotorController/MotorController.ino','#define MOTOR_BIT PB5','#define MOTOR_BOARD_IDENT "SRC_BOARD:V3-1.0,MOTOR,D9,20000"\n#define MOTOR_BIT PB5')
edit('MotorController/MotorController.ino','#define MOTOR_BIT PB1','#define MOTOR_BOARD_IDENT "SRC_BOARD:V2-1.0,MOTOR,D9,20000"\n#define MOTOR_BIT PB1')
edit('MotorController/MotorController.ino','if(!strcmp(line,"SRC_NANO?")','if(!strcmp(line,"SRC_BOARD?")){Serial.println(F(MOTOR_BOARD_IDENT));return;}\n  if(!strcmp(line,"SRC_NANO?")')
# Pedal session discovers actual family before requesting calibration or enabling haptics.
edit('gui_csharp/src/Services/PedalComm.cs','public event Action<DeviceInfo>? DeviceInfoReceived;','''public event Action<DeviceInfo>? DeviceInfoReceived;
    public Func<ControllerIdentity,string,Task>? PrepareIdentifiedBoardAsync {get;set;}
    public ControllerIdentity? Identity {get;private set;}''')
p=r/'gui_csharp/src/Services/PedalComm.cs';s=p.read_text(encoding='utf-8');start=s.index('            bool matched=false;');end=s.index('            CancellationToken token;',start);s=s[:start]+'''            ControllerIdentity? board=null;timer.Restart();nextPing=0;parser.Reset();
            while(timer.ElapsedMilliseconds<1600 && board==null) {
                if(timer.ElapsedMilliseconds>=nextPing){var probe=PacketCodec.Encode(0x0E,Array.Empty<byte>());port.Write(probe,0,probe.Length);nextPing+=250;}
                try{parser.Feed((byte)port.ReadByte(),(cmd,data)=>{if(cmd==0x0E){var found=ControllerIdentity.Parse(data);if(found?.Role=="HID")board=found;}});}
                catch(TimeoutException){parser.Reset();}
            }
            if(board==null){Log("Firmware precedente o identità non riconosciuta: scegli il modello e aggiorna dalla scheda Firmware.");return false;}
            if(PrepareIdentifiedBoardAsync!=null)PrepareIdentifiedBoardAsync(board,portName).GetAwaiter().GetResult();
            else if(board.Family!=BoardProfile.Current.Family){Log("Famiglia diversa dalla selezione corrente.");return false;}
''' +s[end:];s=s.replace('_serial = port; _cancel =','Identity=board; _serial = port; _cancel =').replace('_serial = null; Array.Clear(_loaded);','_serial = null; Identity=null; Array.Clear(_loaded);');p.write_text(s,encoding='utf-8')
# Motor parser retains legacy decoding for diagnostics, but new sessions require actual family identity.
edit('gui_csharp/src/Services/NanoHandshake.cs','public static NanoIdentity? Parse(string line)\n    {','''public ControllerIdentity? Identification {get;init;}
    public static NanoIdentity? Parse(string line)
    {
        var detected=ControllerIdentity.Parse(line);
        if(detected!=null)return detected.Role=="MOTOR" && detected.Family==BoardProfile.Current.Family
            ? new(detected.Firmware,detected.PwmHz){Identification=detected}:null;''')
edit('gui_csharp/src/Services/NanoComm.cs','public event Action<string>? StatusChanged;','public event Action<string>? StatusChanged;\n    public event Action<ControllerIdentity?,string?>? IdentityChanged;')
edit('gui_csharp/src/Services/NanoComm.cs','BoardProfile.Current.DualLeonardo?"SRC_MOTOR?":"SRC_NANO?"','"SRC_BOARD?"')
edit('gui_csharp/src/Services/NanoComm.cs','if(identity==null) throw','if(identity?.Identification==null) throw')
edit('gui_csharp/src/Services/NanoComm.cs','StatusChanged?.Invoke($"Controller motore connesso su {name} · firmware {identity.Firmware} · D9 · PWM 20 kHz");','IdentityChanged?.Invoke(identity.Identification,name);\n            StatusChanged?.Invoke(identity.Identification.Summary(name)+" · D9 · PWM 20 kHz");')
edit('gui_csharp/src/Services/NanoComm.cs','_port?.Dispose();_port=null;','_port?.Dispose();_port=null;IdentityChanged?.Invoke(null,null);')
# Main window switches profile without entering pedal maintenance during its own identification.
edit('gui_csharp/src/MainWindow.xaml.cs','private bool _firmwareBusy;','private bool _firmwareBusy;\n        private bool _applyingDetectedBoard;')
edit('gui_csharp/src/MainWindow.xaml.cs','FirmwarePanel.ConnectedPort = () => _comm.PortName;','''FirmwarePanel.ConnectedPort = () => _comm.PortName;
            _comm.PrepareIdentifiedBoardAsync=(identity,port)=>Dispatcher.InvokeAsync(async()=>{
                if(_closing||_firmwareBusy)throw new OperationCanceledException();
                BoardSelector.IsEnabled=false;_haptics.SetFirmwareMode(true);
                try {
                    if(identity.Family!=BoardProfile.Current.Family){
                        if(_nanoAuto!=null)await _nanoAuto.SuspendAsync();
                        _comm.Nano.Disconnect();
                        try{BoardProfile.Select(identity.Profile,!_offline);}catch(IOException ex){BoardProfile.Select(identity.Profile,false);AppendDebug(ex.Message);}
                        _nanoAuto?.ReloadForBoard();_applyingDetectedBoard=true;
                        try{BoardSelector.SelectedItem=identity.Profile;ApplyBoard();}finally{_applyingDetectedBoard=false;}
                        _nanoAuto?.Resume(true);
                    }
                    FirmwarePanel.SetHidIdentity(identity,port);
                    BoardSubtitle.Text=identity.Summary(port);AppendDebug("Riconosciuta "+identity.Summary(port));
                }finally{_haptics.SetFirmwareMode(false);BoardSelector.IsEnabled=true;}
            }).Task.Unwrap();
            _comm.Nano.IdentityChanged+=(identity,port)=>{if(!_closing)Dispatcher.InvokeAsync(()=>FirmwarePanel.SetMotorIdentity(identity,port));};''')
edit('gui_csharp/src/MainWindow.xaml.cs','if(BoardSelector.SelectedItem is not BoardProfile p || p==BoardProfile.Current)return;','if(_applyingDetectedBoard || BoardSelector.SelectedItem is not BoardProfile p || p==BoardProfile.Current)return;')
edit('gui_csharp/src/MainWindow.xaml.cs','FirmwarePanel.SetDeviceInfo(null);','if(!connected)FirmwarePanel.SetHidIdentity(null,null);\n                FirmwarePanel.SetDeviceInfo(null);')
# Actual device identity displayed separately for HID and motor.
edit('gui_csharp/src/Controls/FirmwareControl.xaml','<ComboBox x:Name="NanoPorts"','<TextBlock x:Name="MotorFirmwareDetails" Text="Controller motore non identificato" Foreground="#6DDCFF" Margin="0,0,0,8" TextWrapping="Wrap"/>\n     <ComboBox x:Name="NanoPorts"')
edit('gui_csharp/src/Controls/FirmwareControl.xaml.cs','public void SetDeviceInfo(DeviceInfo? info)=>DeviceFirmwareDetails.Text=info?.Summary??"Leonardo: versione non ancora letta.";','''private ControllerIdentity? _hidIdentity;
    private string? _hidPort;
    public void SetHidIdentity(ControllerIdentity? identity,string? port){_hidIdentity=identity;_hidPort=port;SetDeviceInfo(null);}
    public void SetMotorIdentity(ControllerIdentity? identity,string? port)=>MotorFirmwareDetails.Text=identity?.Summary(port)??"Controller motore non identificato";
    public void SetDeviceInfo(DeviceInfo? info)=>DeviceFirmwareDetails.Text=_hidIdentity?.Summary(_hidPort)??"Scheda non identificata · selezione manuale disponibile per il caricamento";''')
edit('gui_csharp/src/Controls/FirmwareControl.xaml.cs','var p=BoardProfile.Current;','var p=BoardProfile.Current;\n        SetHidIdentity(null,null);SetMotorIdentity(null,null);\n        UploadLeonardo.Content="Carica "+p.ReleaseLabel+" · pedali HID";')
edit('gui_csharp/src/Controls/FirmwareControl.xaml.cs','UploadNano.Content=p.DualLeonardo?"Carica firmware Leonardo motore":"Carica firmware Nano";','UploadNano.Content="Carica "+p.ReleaseLabel+" · vibrazione";')
# Validate firmware family/role before invoking uploader.
edit('gui_csharp/src/Services/DualFirmwareUploader.cs','if(nano && !Encoding.ASCII.GetString(image.FlashBytes).Contains(avrNano?"SRC_NANO:3.0.0":"SRC_MOTOR:3.0.0"))throw new IOException("Immagine controller motore non riconosciuta.");','if(!Encoding.ASCII.GetString(image.FlashBytes).Contains($"SRC_BOARD:{profile.ReleaseLabel},{(nano?"MOTOR":"HID")},"))throw new IOException("Famiglia o ruolo dell’immagine firmware non corrispondente alla selezione.");')
# Separate binary resource for V2 and V3 HID.
p=r/'gui_csharp/src/PedalCalibrator3Axis.csproj';s=p.read_text(encoding='utf-8-sig').replace('Firmware\\Leonardo.hex" LogicalName="Firmware.Leonardo.hex"','Firmware\\LeonardoNano.hex" LogicalName="Firmware.LeonardoNano.hex"');anchor='<EmbeddedResource Include="..\\..\\Firmware\\GrayD10.hex"';s=s.replace(anchor,'<EmbeddedResource Include="..\\..\\Firmware\\LeonardoDual.hex" LogicalName="Firmware.LeonardoDual.hex" />\n    '+anchor).replace('<Version>4.0.1</Version>','<Version>4.1.0</Version>');p.write_text(s,encoding='utf-8')
p=r/'scripts/build.ps1';s=p.read_text(encoding='utf-8-sig').replace("Name='Leonardo';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra=''","Name='LeonardoNano';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra='-DX1F_FAMILY=2'");anchor="        @{Name='GrayD10'";s=s.replace(anchor,"        @{Name='LeonardoDual';Sketch='SRC_Pedaliera';Fqbn='arduino:avr:leonardo';Extra='-DX1F_FAMILY=3';Product='SRC-X1F ESPORTS';Pid='0x8067'},\n"+anchor).replace("version='4.0.1'","version='4.1.0'");p.write_text(s,encoding='utf-8')
for rel in ['scripts/build-installer.ps1','tests/release-checks.ps1']:
 p=r/rel;s=p.read_text(encoding='utf-8-sig').replace("'Leonardo','Nano'","'LeonardoNano','LeonardoDual','Nano'").replace("'Leonardo.hex','Nano.hex'","'LeonardoNano.hex','LeonardoDual.hex','Nano.hex'").replace("'Firmware/Leonardo.hex'","'Firmware/LeonardoNano.hex','Firmware/LeonardoDual.hex'").replace('4.0.1.0','4.1.0.0');p.write_text(s,encoding='utf-8')
for rel in ['gui_csharp/src/Controls/FirmwareControl.xaml','gui_csharp/src/MainWindow.xaml','gui_csharp/src/Localization/catalog.json']:
 p=r/rel;s=p.read_text(encoding='utf-8-sig').replace('4.0.1','4.1.0').replace('UNIFICATO 4.0','UNIFICATO 4.1');p.write_text(s,encoding='utf-8')
print('Identities and automatic discovery implemented.')
