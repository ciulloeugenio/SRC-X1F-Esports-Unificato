using System.Windows;
using System.Windows.Controls;
using PedalCalibrator3Axis.Models;

namespace PedalCalibrator3Axis.Controls;

public partial class AppSettingsControl : UserControl
{
    private bool _loading, _sourceLoading;
    public event Action<byte>? BrakeSourceChanged;
    public Func<string,Task<bool>>? ConnectNano { get;set; }
    public Action? DisconnectNano {get;set;}
    public event Action<bool>? AutoNanoChanged;
    private bool _syncAuto;
    public Func<string?>? MotorPort {get;set;}
    public void SetAutoNanoEnabled(bool enabled)
    {
        _syncAuto=true;
        try { AutoNanoConnect.IsChecked=enabled; } finally { _syncAuto=false; }
    }
    public void SelectMotorPort(string? port)
    {
        if(port==null || port==LeonardoPort?.Invoke())return;
        if(!NanoPort.Items.Contains(port))ApplyNanoPorts(NanoPort.Items.Cast<string>().Append(port).ToArray());
        NanoPort.SelectedItem=port;
    }
    private void OnAutoNanoChanged(object sender,RoutedEventArgs e){if(!_syncAuto)AutoNanoChanged?.Invoke(AutoNanoConnect.IsChecked==true);}
    public Func<string?>? LeonardoPort {get;set;}
    private bool _refreshingPorts;
    public void ApplyNanoPorts(IEnumerable<string> ports)
    {
        string? previous=NanoPort.SelectedItem as string;
        var available=ports.Where(p=>!string.Equals(p,LeonardoPort?.Invoke(),StringComparison.OrdinalIgnoreCase)).ToArray();
        NanoPort.ItemsSource=available;
        var saved=MotorPort?.Invoke();
        NanoPort.SelectedItem=available.Contains(saved)?saved:available.Contains(previous)?previous:available.Length==1?available[0]:null;
        if(available.Length>0 && NanoStatus.Text.StartsWith("Nessuna porta motore"))NanoStatus.Text="Seleziona la porta motore.";
        if(available.Length==0)NanoStatus.Text="Nessuna porta motore disponibile. Verifica il collegamento USB.";
    }
    public void ApplyInventory(IReadOnlyList<Services.FirmwareDevice> devices)
    {
        if(NanoPort.IsDropDownOpen)return;
        var dual=Services.BoardProfile.Current.DualLeonardo;
        var ports=devices.Where(d=>d.MotorCandidate(dual) || (dual && d.PnpId==""))
            .Select(d=>d.Port).Where(p=>p!=LeonardoPort?.Invoke()).ToArray();
        if(!ports.SequenceEqual(NanoPort.Items.Cast<string>()))ApplyNanoPorts(ports);
    }
    private async Task RefreshNanoPorts()
    {
        if(_refreshingPorts)return;_refreshingPorts=true;
        try { ApplyInventory(await Task.Run(Services.FirmwareDevices.List)); }
        catch(Exception ex){NanoStatus.Text="Elenco porte: "+ex.Message;}
        finally{_refreshingPorts=false;}
    }
    public void SetNanoStatus(string status)=>NanoStatus.Text=status;
    public void SetHardwareConnected(bool connected)=>BrakeSourceSelector.IsEnabled=connected&&!Services.BoardProfile.Current.Gray;
    public void ApplyBoard(){
        bool gray=Services.BoardProfile.Current.Gray;
        MotorSettings.Visibility=gray?Visibility.Collapsed:Visibility.Visible;
        MotorSettingsTitle.Text=Services.BoardProfile.Current.DualLeonardo?"Leonardo motore · D9":"Nano motore · D9";
        NanoConnectButton.Content="Connetti motore";
        AutoNanoConnect.Content="Connessione automatica al controller motore riconosciuto";
        BrakeSourceSelector.IsEnabled=false;
        SourceNote.Text=gray?"Scheda grigia: HX711 fisso. Calibra gas e frizione nel campo 0–1023; uscita HID sempre 0–32767.":"Tarature separate per INA333 e HX711. Ricalibra MIN e MAX per ogni sorgente al primo utilizzo.";
        if(gray){SetBrakeSource(1);BrakeSourceDetails.Text="HX711 su D2/D3; gas su A0, frizione su A1. Il motore su D10 usa la stessa USB dei pedali.";}
    }
    public void SetBrakeSource(byte source)
    {
        _sourceLoading=true;BrakeSourceSelector.SelectedIndex=source;_sourceLoading=false;UpdateBrakeDetails(source);
    }
    private void UpdateBrakeDetails(int source)=>BrakeSourceDetails.Text=Services.BoardProfile.Current.Gray
        ? "Modulo HX711 a 80 campioni/s (12,5 ms), configurazione confermata: DT su D2, SCK su D3. Scadenza del campione a 100 ms; nessuna interpolazione aggiunta."
        : source==1
        ? "HX711: ingresso differenziale dedicato alla cella, ADC 24 bit nominali. Nello schema RATE alto: 80 campioni/s (12,5 ms). Risposta più lenta dell'INA333; i 24 bit nominali non sono 24 bit utili. Nessuna interpolazione aggiunta."
        : "INA333 + ADS1115: aggiornamento più rapido del freno, ADC 16 bit con conversioni condivise. Più sensibile a guadagno, offset e saturazione del circuito analogico. Campionamento effettivo e rumore richiedono misura sulla scheda.";
    private void OnBrakeSourceChanged(object sender,SelectionChangedEventArgs e)
    {
        if(_sourceLoading||BrakeSourceSelector.SelectedIndex<0)return;
        UpdateBrakeDetails(BrakeSourceSelector.SelectedIndex);BrakeSourceChanged?.Invoke((byte)BrakeSourceSelector.SelectedIndex);
    }
    private async void OnNanoRefresh(object sender,RoutedEventArgs e)=>await RefreshNanoPorts();
    private async void OnNanoConnect(object sender,RoutedEventArgs e)
    {
        if(NanoPort.SelectedItem is not string port||ConnectNano==null){NanoStatus.Text="Seleziona la COM del controller motore.";return;}
        NanoConnectButton.IsEnabled=false;
        NanoStatus.Text=$"Connessione a {port}: attendo avvio e identificazione del controller motore (fino a 10 secondi). Chiudi il monitor seriale Arduino IDE.";
        try{await ConnectNano(port);}finally{NanoConnectButton.IsEnabled=true;}
    }
    private void OnNanoDisconnect(object sender,RoutedEventArgs e){DisconnectNano?.Invoke();NanoStatus.Text="Controller motore disconnesso";}

    public event Action<AppPreferences>? PreferencesChanged;
    public AppSettingsControl()
    {
        InitializeComponent();UpdateBrakeDetails(0);
        Loaded+=async(_,_)=>{if(!Environment.GetCommandLineArgs().Contains("--offline"))await RefreshNanoPorts();};
        _loading = true; LanguageSelector.ItemsSource = L.LanguageNames; LanguageSelector.SelectedIndex = 0; _loading = false;
    }
    public void Apply(AppPreferences settings)
    {
        _loading = true;
        StartWithWindows.IsChecked = settings.StartWithWindows;
        StartMinimized.IsChecked = settings.StartMinimized;
        CloseToTray.IsChecked = settings.CloseToTray;
        LanguageSelector.SelectedIndex = Array.IndexOf(L.Languages, settings.Language);
        _loading = false;
    }
    public void SetStatus(string status) => SaveStatus.Text = status;
    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e) => Publish();
    private void OnChanged(object sender, RoutedEventArgs e) => Publish();
    private void Publish()
    {
        if (_loading || LanguageSelector.SelectedIndex < 0) return;
        PreferencesChanged?.Invoke(new AppPreferences {
            Language = L.Languages[LanguageSelector.SelectedIndex],
            StartWithWindows = StartWithWindows.IsChecked == true,
            StartMinimized = StartMinimized.IsChecked == true,
            CloseToTray = CloseToTray.IsChecked == true
        });
    }
}
