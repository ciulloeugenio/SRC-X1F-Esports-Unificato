using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PedalCalibrator3Axis;
using PedalCalibrator3Axis.Controls;
using PedalCalibrator3Axis.Models;
using PedalCalibrator3Axis.Services;
internal static class Program
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static void Reject(Action action,string message){try{action();}catch(ArgumentException){checks++;return;}throw new Exception(message);}
    [STAThread] static int Main(string[] args)
    {
        try
        {
            Check(args.Contains("--offline"),"Tests must run offline");
            if(args.Contains("--ports")) {
                foreach(var device in FirmwareDevices.List())Console.WriteLine($"{device.Port} | {device.Caption} | NanoCandidate={device.IsNanoCandidate}");
                return 0;
            }
            var app=new App(false);app.InitializeComponent();
            {
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
            var panel=new HapticSettingsControl(file);
            ((Slider)panel.FindName("ManualHapticPower")).Value=102;
            ((Slider)panel.FindName("AbsPower")).Value=44;
            ((Slider)panel.FindName("LockPower")).Value=58;
            panel.Save();
            var again=new HapticSettingsControl(file);
            Check(((Slider)again.FindName("ManualHapticPower")).Value==102,"manual power restored after restart");
            Check(again.Settings.AbsIntensity==44 && again.Settings.LockIntensity==58,"ABS and lock restored");
            File.Delete(file);
            var save=new CalibrationSave();
            save.Sent(100); save.Accepted(true); save.Sent(500);
            Check(!save.Begin(2200) && save.FlushOnClose,"wait for ACK and flush on exit");
            save.Accepted(true);
            Check(!save.Begin(1999) && save.Begin(2000) && !save.Begin(4500),"coalesce changes");
            save.Completed(false,4500);
            Check(save.Begin(6000),"retry refused EEPROM save");
            save.Completed(true,6100);
            Check(!save.Begin(9000) && !save.FlushOnClose,"no redundant save");
            save.Sent(9100);save.Accepted(false);
            Check(!save.Begin(12000),"rejected edit does not trigger a write");
            save.Sent(13000);
            Check(!save.TimedOut(15999) && save.TimedOut(16000),"recover missing acknowledgement");
            }
            var p=new PedalCalibration{RawMin=32767,RawMax=0,Invert=true};p.Validate(0);
            Check(PedalCalibration.FromBytes(p.ToBytes()).RawMin==32767,"ADS full-range/decreasing calibration roundtrip");
            Check(p.ToBytes().Length==45,"wire layout");
            new PedalCalibration{RawMin=-8388608,RawMax=8388607}.Validate(1);checks++;
            Reject(()=>new PedalCalibration{RawMax=32768}.Validate(0),"invalid ADS range");
            Reject(()=>new PedalCalibration{RawMin=10,RawMax=10}.Validate(1),"zero range");
            Reject(()=>new PedalCalibration{EmaAlpha=float.NaN}.Validate(1),"NaN filter");
            var profile=new PedalProfile{BrakeSource=1,Brake=new(){RawMin=-500000,RawMax=4500000}};
            Check(PedalProfile.FromJson(profile.ToJson())!.BrakeSource==1,"profile preserves source");
            Reject(()=>new PedalProfile{BrakeSource=2}.ToJson(),"invalid source");
            byte[] source=PacketCodec.Encode(0x0C,new byte[]{1});int received=0;var parser=new PacketCodec();
            foreach(byte b in source)parser.Feed(b,(cmd,data)=>{Check(cmd==0x0C&&data.SequenceEqual(new byte[]{1}),"source packet");received++;});
            source[^1]^=1;foreach(byte b in source)parser.Feed(b,(_,_)=>received++);
            Check(received==1,"corrupt source packet rejected");
            var leonardo=FirmwareImage.Parse(FirmwareTools.Resource("LeonardoNano.hex"));
            var nano=FirmwareImage.Parse(FirmwareTools.Resource("Nano.hex"));
            Check(leonardo.HasProductName,"Leonardo USB identity");
            Check(!nano.HasProductName&&Encoding.ASCII.GetString(nano.FlashBytes).Contains("SRC_NANO:3.0.0"),"Nano identity separate from HID");
            Check(leonardo.Sha256!=nano.Sha256,"images distinct");
            Reject(()=>FirmwareImage.Parse(Encoding.ASCII.GetBytes(":020000000000FF\n:00000001FF")),"bad HEX checksum");
            Reject(()=>FirmwareImage.Parse(Encoding.ASCII.GetBytes(":0270000000008E\n:00000001FF")),"bootloader overwrite rejected");
            Check(new FirmwareDevice("COM1","SRC","id","usb","2371","8067").IsSupported,"custom VID recognized");
            Check(!new FirmwareDevice("COM2","FT232","id","usb","0403","6001").IsSupported,"Nano FT232 not mistaken for Leonardo");
            checks+=AutoNanoTests.Run().GetAwaiter().GetResult();
            var ftdi=new FirmwareDevice("COM5","USB Serial Port (COM5)",@"FTDIBUS\VID_0403+PID_6001+ABC\0000","usb","0403","6001");
            var leo=new FirmwareDevice("COM7","Leonardo (COM7)",@"USB\VID_2371&PID_8067","usb2","2371","8067");
            var bluetooth=new FirmwareDevice("COM22","Bluetooth",@"BTHENUM\fixture","","","");
            var inventory=FirmwareDevices.MergePorts(new[]{"COM22","COM7","COM5","COM10","com5"},new[]{ftdi,leo,bluetooth,new FirmwareDevice("COM99","stale","","","","")});
            Check(inventory.Select(d=>d.Port).SequenceEqual(new[]{"COM5","COM7","COM10","COM22"}),"complete deduplicated natural COM order, stale WMI entry excluded");
            Check(inventory.Single(d=>d.Port=="COM5").IsNanoCandidate,"FTDIBUS FT232 included as Nano candidate");
            Check(!leo.IsNanoCandidate&&!bluetooth.IsNanoCandidate,"Leonardo and Bluetooth excluded from Nano selection");
            Check(inventory.Single(d=>d.Port=="COM10").IsNanoCandidate,"port without WMI metadata remains selectable");
            Check(FirmwareDevices.MergePorts(new[]{"COM5"},Array.Empty<FirmwareDevice>()).Single().Port=="COM5","WMI unavailable fallback keeps COM5");
            Check(!ftdi.ToString().Contains("non riconosciuta"),"FT232 no misleading unrecognized-board label");
            Check(NanoIdentity.Parse("SRC_NANO:3.0.0,D9,20000\r")!=null,"existing Nano firmware accepted");
            Check(NanoIdentity.Parse("SRC_NANO:3.0.1,D9,20000")!=null,"compatible patch firmware accepted");
            Check(NanoIdentity.Parse("OTHER:3.0.0,D9,20000")==null&&NanoIdentity.Parse("SRC_NANO:3.0.0,D10,20000")==null,"unrelated identity and wrong motor pin rejected");
            long elapsed=0;int pings=0;
            long firstPing=-1;
            var delayed=NanoHandshake.Wait(()=>{elapsed+=100;if(elapsed<6500||pings==0)throw new TimeoutException();return "SRC_NANO:3.0.0,D9,20000";},()=>{if(firstPing<0)firstPing=elapsed;pings++;},()=>false,()=>elapsed);
            Check(delayed!=null&&elapsed>=6500&&pings>0,"Nano identified after slow 6.5-second bootloader");
            Check(firstPing>=8000,"no serial traffic keeps the old bootloader awake during startup quiet interval");
            elapsed=0;var missing=NanoHandshake.Wait(()=>{elapsed+=100;throw new TimeoutException();},()=>{},()=>false,()=>elapsed);
            Check(missing==null&&elapsed==10000,"missing firmware identification times out cleanly");
            Check(NanoHandshake.Wait(()=>throw new Exception("read must not run"),()=>{},()=>true,()=>0)==null,"handshake cancellation does not touch port");
            try {NanoHandshake.Wait(()=>"SRC_NANO:FAULT",()=>{},()=>false);throw new Exception("fault not reported");}catch(IOException ex){Check(ex.Message.Contains("Watchdog"),"Nano watchdog fault has actionable message");}
            foreach(var family in new[]{1,2,3}) {
                var marker=$"SRC_BOARD:V{family}-1.0,HID,D{(family==1?10:0)},0";
                var parsed=ControllerIdentity.Parse(marker);
                Check(parsed?.Label==$"V{family}-1.0"&&parsed.Role=="HID"&&parsed.Profile==BoardProfile.All[family-1],"family and firmware parsed from device response");
                var bytes=FirmwareImage.Parse(FirmwareTools.Resource(BoardProfile.All[family-1].HidImage));
                Check(Encoding.ASCII.GetString(bytes.FlashBytes).Contains(marker),"compiled HID image contains matching unique family marker");
            }
            Check(FirmwareImage.Parse(FirmwareTools.Resource("LeonardoNano.hex")).Sha256!=FirmwareImage.Parse(FirmwareTools.Resource("LeonardoDual.hex")).Sha256,"V2 and V3 HID firmware are distinct");
            foreach(var invalid in new[]{"SRC_BOARD:V4-1.0,HID,D0,0","SRC_BOARD:V1-1.0,HID,D9,0","SRC_BOARD:V1-1.0,MOTOR,D9,20000","SRC_BOARD:V2-1.0,HID,D10,0","SRC_BOARD:V3-1.0,MOTOR,D9,1000","SRC_BOARD:V2-0.0,HID,D0,0","SRC_BOARD:V2-1.0,OTHER,D0,0","SRC_BOARD:V2-1.0,HID,D0,0,junk"})Check(ControllerIdentity.Parse(invalid)==null,"invalid or inconsistent identity rejected");
            var updatedIdentity=ControllerIdentity.Parse("SRC_BOARD:V3-1.2.3,HID,D0,0");
            Check(updatedIdentity?.Label=="V3-1.2.3","future firmware version is shown from device");
            var window=new MainWindow();var root=(FrameworkElement)window.Content;
            var limitCard=new PedalCardControl();limitCard.Init("GAS","Rx",0,Colors.Green);
            limitCard.SetCalibration(new PedalCalibration{RawMin=0,RawMax=5000});limitCard.UpdateTelemetry(0,0);
            int emitted=0,errors=0;limitCard.CalibrationChanged+=(_,_)=>emitted++;limitCard.CalibrationError+=_=>errors++;
            ((Button)limitCard.FindName("BtnSetMax")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(limitCard.Calibration.RawMax==5000&&((TextBox)limitCard.FindName("TxtMax")).Text=="5000"&&emitted==0&&errors==1,"MIN=MAX capture rejected without leaving zero limits in GUI");
            ((TextBox)limitCard.FindName("TxtMax")).Text="0";
            ((TextBox)limitCard.FindName("TxtMax")).RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Check(limitCard.Calibration.RawMax==5000&&emitted==0,"invalid numeric edit restores valid calibration without sending it");
            limitCard.UpdateTelemetry(4000,20000);((Button)limitCard.FindName("BtnSetMax")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(limitCard.Calibration.RawMax==4000&&emitted==1,"valid endpoint capture sends once");
            limitCard.SetCalibration(new PedalCalibration{RawMin=0,RawMax=5000,Invert=true});
            limitCard.UpdateTelemetry(4000,0);((Button)limitCard.FindName("BtnAutoCalib")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            limitCard.UpdateTelemetry(1000,32767);((Button)limitCard.FindName("BtnAutoCalib")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(limitCard.Calibration.RawMin==4000&&limitCard.Calibration.RawMax==1000&&!limitCard.Calibration.Invert,"auto calibration of decreasing sensor avoids double inversion");
            var settings=(AppSettingsControl)window.FindName("SettingsPanel");int changed=0;
            settings.LeonardoPort=()=>"COM7";settings.ApplyNanoPorts(new[]{"COM7","COM5"});
            var nanoSelector=(ComboBox)settings.FindName("NanoPort");
            Check(nanoSelector.Items.Count==1&&(string?)nanoSelector.SelectedItem=="COM5","Nano selector excludes connected Leonardo and selects sole candidate COM5");
            settings.ApplyNanoPorts(new[]{"COM5","COM10"});Check((string?)nanoSelector.SelectedItem=="COM5","refresh preserves selected Nano COM5");
            settings.MotorPort=()=>"COM10";
            settings.ApplyNanoPorts(new[]{"COM5","COM10"});
            Check((string?)nanoSelector.SelectedItem=="COM10","restore saved COM among multiple ports");
            settings.BrakeSourceChanged+=_=>changed++;settings.SetBrakeSource(1);settings.SetBrakeSource(0);
            Check(changed==0,"config synchronization does not send source commands");
            ((ComboBox)settings.FindName("BrakeSourceSelector")).SelectedIndex=1;
            Check(changed==1,"user source change sends one command");
            var tabs=(TabControl)window.FindName("MainTabs");Directory.CreateDirectory("artifacts/tests");
            foreach(var size in new[]{new Size(1366,720),new Size(1920,1040)})
            foreach(int tab in new[]{0,1,2,3})
            {
                tabs.SelectedIndex=tab;root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
                var panel=tab==2?(UserControl)window.FindName("FirmwarePanel"):tab==3?settings:null;
                string[] controls=tab==2?new[]{"UploadLeonardo","UploadNano","LeonardoPorts","NanoPorts"}:tab==3?new[]{"BrakeSourceSelector","NanoPort","NanoConnectButton","LanguageSelector"}:Array.Empty<string>();
                foreach(string name in controls)
                {
                    var c=(FrameworkElement)panel!.FindName(name);var bounds=c.TransformToAncestor(root).TransformBounds(new Rect(c.RenderSize));
                    Check(bounds.Height>10&&bounds.Top>=0&&bounds.Bottom<=size.Height&&bounds.Right<=size.Width,"visible control: "+name);
                }
                var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using var file=File.Create($"artifacts/tests/tab-{tab}-{size.Width:0}.png");png.Save(file);
            }
            var boardSelector=(ComboBox)window.FindName("BoardSelector");
            foreach(var board in BoardProfile.All){
                boardSelector.SelectedItem=board;
                Check(BoardProfile.Current==board,"top selector applies board "+board.Id);
                var image=FirmwareImage.Parse(FirmwareTools.Resource(board.SelectedHidImage));
                Check(image.HasProductName,"valid HID image for "+board.Id);
                if(board.DualLeonardo){
                    var motorImage=FirmwareImage.Parse(FirmwareTools.Resource(board.MotorImage));
                    Check(Encoding.ASCII.GetString(motorImage.FlashBytes).Contains("SRC_MOTOR:3.0.0"),"Leonardo motor distinct identity");
                    Check(NanoIdentity.Parse("SRC_MOTOR:3.0.0,D9,20000")!=null && NanoIdentity.Parse("SRC_NANO:3.0.0,D9,20000")==null,"motor handshake rejects wrong MCU role");
                    var sharedMotor=leo with{Port="COM11",PnpId="V3motor"};
                    settings.ApplyInventory(new[]{leo,sharedMotor,ftdi,bluetooth});
                    Check(nanoSelector.Items.Count==1 && (string?)nanoSelector.SelectedItem=="COM11","V3 shared PID visible in settings");
                    var motorLeo=leo with{Pid="8068",Port="COM12"};
                    Check(!motorLeo.HidCandidate && !ftdi.HidCandidate && leo.HidCandidate,"filter pedal ports by role");
                    Check(!(leo with{Vid="2341",Pid="0036"}).MotorCandidate(true),"exclude bootloader from live motor scan");
                    Check(NanoAutoConnect.Candidates(new[]{ftdi,leo,motorLeo},null,null).SequenceEqual(new[]{motorLeo}),"dual Leonardo discovery excludes HID controller");
                }
                if(board.Gray){
                    Check(NanoAutoConnect.Candidates(new[]{ftdi,leo},null,null).Count==0,"gray never probes external motor controller");
                    Check(!((ComboBox)settings.FindName("BrakeSourceSelector")).IsEnabled,"gray INA selector disabled");
                    Check(board.MotorPin==10 && board.MatchesHardwareInfo(new byte[]{4,1,10}),"gray accepts PCB D10 identity");
                    Check(!board.MatchesHardwareInfo(new byte[]{4,1,9}),"gray rejects obsolete D9 firmware");
                }
                foreach(var size in new[]{new Size(1366,720),new Size(1920,1040)})
                foreach(int tab in new[]{0,1,2,3}){
                    tabs.SelectedIndex=tab;root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
                    var selectorBounds=boardSelector.TransformToAncestor(root).TransformBounds(new Rect(boardSelector.RenderSize));
                    Check(selectorBounds.Height>20&&selectorBounds.Bottom<size.Height,"board menu remains visible");
                    var panel=(UserControl)window.FindName("FirmwarePanel");
                    Check(((FrameworkElement)panel.FindName("MotorBox")).Visibility==(board.Gray?Visibility.Collapsed:Visibility.Visible),"motor upload availability");
                    var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file=File.Create($"artifacts/tests/{board.Id}-tab-{tab}-{size.Width:0}.png");png.Save(file);
                }
            }
            // Exercise the real GUI callback from a background discovery thread, pumping WPF instead of opening any COM port.
            var comm=(PedalComm)typeof(MainWindow).GetField("_comm",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.GetValue(window)!;
            foreach(var family in new[]{1,3,2}) {
                var identity=ControllerIdentity.Parse($"SRC_BOARD:V{family}-1.0,HID,D{(family==1?10:0)},0")!;
                var task=Task.Run(()=>comm.PrepareIdentifiedBoardAsync!(identity,"COM77"));
                var frame=new System.Windows.Threading.DispatcherFrame();
                task.ContinueWith(_=>window.Dispatcher.BeginInvoke(new Action(()=>frame.Continue=false)));
                System.Windows.Threading.Dispatcher.PushFrame(frame);task.GetAwaiter().GetResult();
                Check(BoardProfile.Current.Family==family&&((BoardProfile)boardSelector.SelectedItem!).Family==family,"detected hardware automatically updates profile and dropdown");
                var firmwarePanel=(FirmwareControl)window.FindName("FirmwarePanel");
                Check(((TextBlock)firmwarePanel.FindName("DeviceFirmwareDetails")).Text.Contains($"V{family}-1.0")&&((TextBlock)firmwarePanel.FindName("DeviceFirmwareDetails")).Text.Contains("COM77"),"GUI shows actual HID identity and port");
                if(family!=1){
                    var motor=ControllerIdentity.Parse($"SRC_BOARD:V{family}-1.0,MOTOR,D9,20000")!;
                    Check(NanoIdentity.Parse($"SRC_BOARD:V{family}-1.0,MOTOR,D9,20000")?.Identification==motor,"new motor identity accepted for matching family");
                    Check(NanoIdentity.Parse($"SRC_BOARD:V{(family==2?3:2)}-1.0,MOTOR,D9,20000")==null,"wrong motor family rejected");
                    firmwarePanel.SetMotorIdentity(motor,"COM78");
                    Check(((TextBlock)firmwarePanel.FindName("MotorFirmwareDetails")).Text.Contains($"V{family}-1.0"),"GUI shows motor identity separately");
                }
                tabs.SelectedIndex=2;root.Measure(new Size(1366,720));root.Arrange(new Rect(new Size(1366,720)));root.UpdateLayout();
                var bitmap=new RenderTargetBitmap(1366,720,96,96,PixelFormats.Pbgra32);bitmap.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using var file=File.Create($"artifacts/tests/identity-v{family}.png");png.Save(file);
            }
            BoardProfile.Select(BoardProfile.All[1],false);
            Console.WriteLine($"PASS: {checks} integration/layout checks; 35 screenshots. No serial port opened, no firmware flashed.");
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
