using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using PedalCalibrator3Axis.Models;
using PedalCalibrator3Axis.Services;
namespace PedalCalibrator3Axis.Controls;
public partial class FirmwareControl : UserControl
{
    public Func<Task>? PrepareUploadAsync {get;set;}
    public Action<bool>? CompleteUpload {get;set;}
    public Func<string?>? ConnectedMotorPort {get;set;}
    public Func<string?>? ConnectedPort {get;set;}
    public bool IsBusy {get;private set;}
    public string? LastUploadedNanoPort {get;private set;}
    public FirmwareControl(){InitializeComponent();Loaded+=async(_,_)=>{if(!Environment.GetCommandLineArgs().Contains("--offline"))await Refresh();};}
    private ControllerIdentity? _hidIdentity;
    private string? _hidPort;
    public void SetHidIdentity(ControllerIdentity? identity,string? port){_hidIdentity=identity;_hidPort=port;SetDeviceInfo(null);}
    public void SetMotorIdentity(ControllerIdentity? identity,string? port)=>MotorFirmwareDetails.Text=identity?.Summary(port)??"Controller motore non identificato";
    public void SetDeviceInfo(DeviceInfo? info)=>DeviceFirmwareDetails.Text=_hidIdentity?.Summary(_hidPort)??"Scheda non identificata · selezione manuale disponibile per il caricamento";
    public void RefreshLanguage() { }
    public void ApplyBoard() {
        var p=BoardProfile.Current;
        SetHidIdentity(null,null);SetMotorIdentity(null,null);
        UploadLeonardo.Content="Carica "+p.ReleaseLabel+" · pedali HID";
        MotorBox.Visibility=p.Gray?Visibility.Collapsed:Visibility.Visible;
        MotorDescription.Text=p.DualLeonardo?"ATmega32U4 · D9 (PB5/OC1A) → R22 → TC4420 → MOSFET\nPWM 20 kHz · arresto a scadenza comando":"ATmega328P · D9 (PB1/OC1A) → TC4420 → MOSFET\nPWM 20 kHz · arresto a scadenza comando";
        MotorTitle.Text=p.DualLeonardo?"LEONARDO · VIBRAZIONE D9":"NANO · VIBRAZIONE D9";
        ConfirmNano.Content=p.DualLeonardo?"Confermo la porta del Leonardo motore":"Confermo la porta del Nano";
        UploadNano.Content="Carica "+p.ReleaseLabel+" · vibrazione";
        OldBootloader.Visibility=p.DualLeonardo?Visibility.Collapsed:Visibility.Visible;
        HidDescription.Text=p.Gray?"ATmega32U4 · A0/A1 + HX711 D2/D3 · motore "+("D"+p.MotorPin):"ATmega32U4 · ADS1115 AIN0/AIN1 · INA333 AIN2 / HX711 D4/D5";
        ConfirmLeonardo.IsChecked=ConfirmNano.IsChecked=false;
        LeonardoPorts.ItemsSource=NanoPorts.ItemsSource=null;
    }
    private async Task Refresh()
    {
        if(IsBusy)return;RefreshButton.IsEnabled=false;
        try
        {
            var devices=await Task.Run(FirmwareDevices.List);
            string? previousNano=ConnectedMotorPort?.Invoke() ?? (NanoPorts.SelectedItem as FirmwareDevice)?.Port;
            LeonardoPorts.ItemsSource=devices.Where(x=>x.IsSupported && !x.DedicatedMotor && x.Port!=ConnectedMotorPort?.Invoke()).ToArray();
            var nanoPorts=devices.Where(x=>(BoardProfile.Current.DualLeonardo?x.IsSupported:x.IsNanoCandidate) && x.Port!=ConnectedPort?.Invoke()).ToArray();
            NanoPorts.ItemsSource=nanoPorts;
            NanoPorts.SelectedItem=nanoPorts.SingleOrDefault(x=>x.Port==previousNano) ?? (nanoPorts.Length==1?nanoPorts[0]:null);
            LeonardoPorts.SelectedItem=devices.SingleOrDefault(x=>x.IsSupported&&x.Port==ConnectedPort?.Invoke());
            ConfirmLeonardo.IsChecked=ConfirmNano.IsChecked=false;
            Status.Text=BoardProfile.Current.Gray?"Scheda grigia: A0/A1, HX711 D2/D3, motore D10. Seleziona la porta 32U4 e conferma.":BoardProfile.Current.DualLeonardo?"Seleziona le due porte USB: HID pedali e Leonardo motore. Per il motore usa USB_MOTOR.":nanoPorts.Length==0?"Nessuna porta Nano disponibile in Windows. Controlla la COM mostrata da Arduino IDE, il cavo e il driver FT232/CH340; poi premi Cerca schede.":"Seleziona la porta Nano mostrata da Arduino IDE. Il bridge USB identifica la porta, non prova da solo il modello della scheda. Nessuna scrittura avviata.";
        }
        catch(Exception ex){Status.Text=ex.Message;}finally{RefreshButton.IsEnabled=true;}
    }
    private async void OnRefresh(object s,RoutedEventArgs e)=>await Refresh();
    private async void OnLeonardo(object s,RoutedEventArgs e)=>await Upload(false);
    private async void OnNano(object s,RoutedEventArgs e)=>await Upload(true);
    private async Task Upload(bool nano)
    {
        if(IsBusy)return;
        LastUploadedNanoPort=null;
        var selected=(nano?NanoPorts:LeonardoPorts).SelectedItem as FirmwareDevice;
        if(selected!=null && selected.Port==(nano?ConnectedPort:ConnectedMotorPort)?.Invoke()){Status.Text="Porta riservata all'altro controller.";return;}
        if(nano && selected!=null && selected.Port==(LeonardoPorts.SelectedItem as FirmwareDevice)?.Port){Status.Text="Le porte HID e motore devono essere diverse.";return;}
        if(selected==null||(nano?ConfirmNano:ConfirmLeonardo).IsChecked!=true){Status.Text="Seleziona e conferma la porta della scheda.";return;}
        IsBusy=true;Enable(false);Progress.Visibility=Visibility.Visible;UploadLog.Clear();bool success=false,finished=false;
        var log=new Progress<string>(line=>{UploadLog.AppendText(line+Environment.NewLine);UploadLog.ScrollToEnd();if(!finished)Status.Text=line;});
        try
        {
            if(PrepareUploadAsync!=null)await PrepareUploadAsync();
            await DualFirmwareUploader.Upload(nano,selected.Port,OldBootloader.IsChecked==true,log);
            if(nano)LastUploadedNanoPort=selected.Port;
            success=true;Status.Text=$"Firmware {(nano?(BoardProfile.Current.DualLeonardo?"Leonardo motore":"Nano motore"):"Leonardo HID")} scritto e verificato. Riconnetti la scheda per provarla.";
        }
        catch(Exception ex){Status.Text="Aggiornamento non confermato: "+ex.Message;UploadLog.AppendText(Status.Text+Environment.NewLine);}
        finally{finished=true;try{CompleteUpload?.Invoke(success);}finally{IsBusy=false;Progress.Visibility=Visibility.Collapsed;Enable(true);ConfirmLeonardo.IsChecked=ConfirmNano.IsChecked=false;}}
    }
    private void Enable(bool b){UploadLeonardo.IsEnabled=UploadNano.IsEnabled=RefreshButton.IsEnabled=LeonardoPorts.IsEnabled=NanoPorts.IsEnabled=OldBootloader.IsEnabled=b;}
    private void OnJoy(object s,RoutedEventArgs e)=>Process.Start(new ProcessStartInfo("control.exe","joy.cpl"){UseShellExecute=true});
    private void OnLicenses(object s,RoutedEventArgs e)
    {
        try{foreach(string n in new[]{"LICENSE-avrdude.txt","avrdude-source.zip","avrdude-arduino-patches-source.zip","AVRDUDE-SOURCES.md"})FirmwareTools.Extract(FirmwareTools.DirectoryPath,n);Process.Start(new ProcessStartInfo(FirmwareTools.DirectoryPath){UseShellExecute=true});}
        catch(Exception ex){Status.Text=ex.Message;}
    }
}
