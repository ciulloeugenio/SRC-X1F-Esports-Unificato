using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using PedalCalibrator3Axis.Models;
using PedalCalibrator3Axis.Services;

namespace PedalCalibrator3Axis
{
    public partial class MainWindow : Window
    {
        private readonly PedalComm _comm = new();
        private readonly HapticService _haptics;
        private int _packetCount = 0;
        private DateTime _lastHzTime = DateTime.Now;
        private readonly System.Windows.Threading.DispatcherTimer _autoConnectTimer = new();
        private readonly bool[] _pedalsLoaded = new bool[3];
        private bool _isConfigReady = false;
        private volatile bool _autoConnectEnabled = !Array.Exists(Environment.GetCommandLineArgs(), x => x == "--offline");
        private volatile bool _closing;
        private bool _firmwareBusy;
        private bool _applyingDetectedBoard;
        private bool _resumeAutoConnect;
        private bool _brakeWarningActive;
        private byte _brakeSource;
        private readonly System.Collections.Generic.Queue<string> _debugLines = new();
        private readonly bool _offline = Environment.GetCommandLineArgs().Contains("--offline");
        private readonly PreferencesStore _preferencesStore = new();
        private AppPreferences _preferences;
        private TrayService? _tray;
        private bool _explicitExit, _sessionEnding;
        private readonly NanoAutoConnect? _nanoAuto;

        public MainWindow()
        {
            if(!_offline)BoardProfile.Load();
            _preferences = _offline ? new AppPreferences() : _preferencesStore.Load();
            L.SetLanguage(_preferences.Language);
            InitializeComponent();
            if (!_offline)
            {
                try { _preferences.StartWithWindows = StartupRegistration.IsEnabled(Environment.ProcessPath!); }
                catch (Exception ex) { AppendDebug(ex.Message); }
                try { _tray = new TrayService(RestoreFromTray, () => { RestoreFromTray(); MainTabs.SelectedIndex = 3; }, RequestExit); }
                catch (Exception ex) { AppendDebug(ex.Message); }
                if (_preferences.StartMinimized) WindowState = WindowState.Minimized;
            }
            SettingsPanel.Apply(_preferences);
            SettingsPanel.PreferencesChanged += SavePreferences;
            SettingsPanel.BrakeSourceChanged += source => { if(_comm.IsConnected && !_firmwareBusy) { CardBrake.IsEnabled=false; _comm.SetBrakeSource(source); } };
            if(!_offline)_nanoAuto=new NanoAutoConnect(_comm.Nano,new NanoDeviceStore());
            SettingsPanel.SetAutoNanoEnabled(_nanoAuto?.Enabled??true);
            SettingsPanel.AutoNanoChanged+= enabled=>{_nanoAuto?.SetEnabled(enabled);if(enabled&&!_firmwareBusy)_=_nanoAuto?.TryConnectAsync(_comm.PortName);};
            SettingsPanel.MotorPort = () => _comm.Nano.PortName ?? _nanoAuto?.Remembered?.Port;
            SettingsPanel.ConnectNano = port => _nanoAuto?.ConnectManualAsync(port)??Task.FromResult(false);
            SettingsPanel.LeonardoPort = ()=>_comm.PortName;
            SettingsPanel.DisconnectNano = ()=>{_nanoAuto?.DisconnectManually();SettingsPanel.SetAutoNanoEnabled(false);};
            void NanoStatus(string status){if(!_closing)Dispatcher.InvokeAsync(()=>{SettingsPanel.SetNanoStatus(status);SettingsPanel.SetAutoNanoEnabled(_nanoAuto?.Enabled??true);AppendDebug(status);});}
            _comm.Nano.StatusChanged += NanoStatus;
            if(_nanoAuto!=null)_nanoAuto.StatusChanged+=NanoStatus;
            _comm.BrakeSourceReceived += source => { if(!_closing)Dispatcher.InvokeAsync(()=> {
                _brakeSource=source;_isConfigReady=false;Array.Clear(_pedalsLoaded);
                CardGas.IsEnabled=CardBrake.IsEnabled=CardClutch.IsEnabled=false;
                SettingsPanel.SetBrakeSource(source);
                ((System.Windows.Controls.TextBlock)CardBrake.FindName("TxtTitle")).Text=source==0?"FRENO (INA333)":"FRENO (HX711)";
            }); };

            L.Changed += RefreshLanguage;
            _haptics = new HapticService(_comm);
            _haptics.Configure(HapticsPanel.Settings);
            FirmwarePanel.PrepareUploadAsync = PrepareFirmware;
            FirmwarePanel.CompleteUpload = FinishFirmware;
            FirmwarePanel.ConnectedPort = () => _comm.PortName;
            FirmwarePanel.ConnectedMotorPort = () => _comm.Nano.PortName;
            _comm.PrepareIdentifiedBoardAsync=(identity,port)=>Dispatcher.InvokeAsync(async()=>{
                if(_closing||_firmwareBusy)throw new OperationCanceledException();
                BoardSelector.IsEnabled=FirmwarePanel.IsEnabled=SettingsPanel.IsEnabled=false;_haptics.SetFirmwareMode(true);
                try {
                    if(identity.Family!=BoardProfile.Current.Family){
                        if(_nanoAuto!=null)await _nanoAuto.SuspendAsync();
                        _comm.Nano.Disconnect();
                        try{BoardProfile.Select(identity.Profile,!_offline);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){BoardProfile.Select(identity.Profile,false);AppendDebug(ex.Message);}
                        _nanoAuto?.ReloadForBoard();_applyingDetectedBoard=true;
                        try{BoardSelector.SelectedItem=identity.Profile;ApplyBoard();}finally{_applyingDetectedBoard=false;}
                        _nanoAuto?.Resume(true);
                    }
                    FirmwarePanel.SetHidIdentity(identity,port);
                    BoardSubtitle.Text=identity.Summary(port);AppendDebug("Riconosciuta "+identity.Summary(port));
                }finally{_haptics.SetFirmwareMode(false);BoardSelector.IsEnabled=FirmwarePanel.IsEnabled=SettingsPanel.IsEnabled=true;}
            }).Task.Unwrap();
            _comm.Nano.IdentityChanged+=(identity,port)=>{if(!_closing)Dispatcher.InvokeAsync(()=>{FirmwarePanel.SetMotorIdentity(identity,port);SettingsPanel.SelectMotorPort(port);RefreshPorts();});};
            HapticsPanel.SettingsChanged += _haptics.Configure;
            HapticsPanel.TestRequested += TestHaptic;
            _haptics.StatusChanged += status => { if (!_closing) Dispatcher.InvokeAsync(() => HapticsPanel.SetStatus(status)); };
            if (!Array.Exists(Environment.GetCommandLineArgs(), x => x == "--offline")) _haptics.Start();

            // Inizializzazione Cards dei 3 assi (Frizione Rz, Freno Ry, Gas Rx)
            CardClutch.Init(L.T("FRIZIONE"), "Rz", 2, Color.FromRgb(0, 229, 255));
            CardBrake.Init(L.T("FRENO"), "Ry", 1, Color.FromRgb(255, 60, 0));
            CardGas.Init(L.T("ACCELERATORE"), "Rx", 0, Color.FromRgb(0, 255, 102));

            // Sottoscrizione modifiche taratura da UI
            CardGas.CalibrationChanged += OnPedalCalibrationChanged;
            CardBrake.CalibrationChanged += OnPedalCalibrationChanged;
            CardClutch.CalibrationChanged += OnPedalCalibrationChanged;
            foreach(var card in new[]{CardGas,CardBrake,CardClutch})
                card.CalibrationError += message=>{TxtLog.Text=message;AppendDebug(message);};

            // Sottoscrizione eventi seriali
            _comm.TelemetryReceived += OnTelemetryReceived;
            _comm.PedalCalibrationReceived += OnPedalCalibrationReceived;
            _comm.ConnectionChanged += OnConnectionChanged;
            _comm.LogMessage += OnLogMessage;
            _comm.AckReceived += OnAckReceived;
            _comm.DeviceInfoReceived += info => { if (!_closing) Dispatcher.InvokeAsync(() => FirmwarePanel.SetDeviceInfo(info)); };

            CardGas.IsEnabled = CardBrake.IsEnabled = CardClutch.IsEnabled = false;
            RefreshPorts();

            // Connessione automatica immediata all'avvio
            Loaded += (s, e) =>
            {
                if(!_offline)_=_nanoAuto?.TryConnectAsync(_comm.PortName);
                if (_preferences.StartMinimized && _preferences.CloseToTray && _tray != null)
                { ShowInTaskbar = false; Hide(); }
                System.Threading.Tasks.Task.Run(() =>
                {
                    if (!_closing && _autoConnectEnabled) _comm.FindAndConnect();
                });
            };

            // Watcher di riconnessione automatica ogni 1.5 secondi se disconnesso
            _autoConnectTimer.Interval = TimeSpan.FromSeconds(1.5);
            _autoConnectTimer.Tick += (s, e) =>
            {
                if(++_portTicks%2==0)RefreshPorts();
                if(!_closing&&!_firmwareBusy&&!_offline)_=_nanoAuto?.TryConnectAsync(_comm.PortName);
                if (_autoConnectEnabled && !_closing && !_comm.IsConnected)
                {
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        if (_autoConnectEnabled && !_closing && !_comm.IsConnected)
                        {
                            if (!_closing && _autoConnectEnabled) _comm.FindAndConnect();
                        }
                    });
                }
            };
            _autoConnectTimer.Start();

            // Disconnessione e rilascio immediato della porta COM quando si clicca sulla 'X'
            Closing += (s, e) =>
            {
                var behavior = WindowLifecycle.OnClose(FirmwarePanel.IsBusy || _firmwareBusy, _preferences.CloseToTray, _tray != null, _explicitExit, _sessionEnding);
                if (behavior == WindowCloseBehavior.KeepOpen)
                {
                    e.Cancel = true; _explicitExit = false;
                    Dispatcher.InvokeAsync(() => { if (!_closing) RestoreFromTray(); });
                    TxtLog.Text = L.T("Attendi la fine del caricamento firmware prima di chiudere."); return;
                }
                if (behavior == WindowCloseBehavior.HideToTray)
                { e.Cancel = true; ShowInTaskbar = false; Hide(); return; }
                _closing = true;
                _autoConnectEnabled = false;
                _autoConnectTimer.Stop();
                _nanoAuto?.Dispose();
                if (!_offline) HapticsPanel.Save();
                _haptics.Dispose();
                _comm.Disconnect();
            };
            Closed += (s, e) =>
            {
                L.Changed -= RefreshLanguage;
                Application.Current.SessionEnding -= OnSessionEnding;
                _tray?.Dispose();
                _comm.Dispose();
                Application.Current.Shutdown(0);
            };
            Application.Current.SessionEnding += OnSessionEnding;
            RefreshLanguage();
            BoardSelector.ItemsSource=BoardProfile.All;BoardSelector.SelectedItem=BoardProfile.Current;
            ApplyBoard();
        }
        private void ApplyBoard(){
            FirmwarePanel.ApplyBoard();SettingsPanel.ApplyBoard();
            SettingsPanel.SetAutoNanoEnabled(_nanoAuto?.Enabled??true);
            BoardSubtitle.Text=BoardProfile.Current.Gray?"Rx gas A0 · Ry HX711 · Rz frizione A1 · motore D10":"Rx gas AIN0 · Ry INA333/HX711 · Rz frizione AIN1";
            if(BoardProfile.Current.Gray)_brakeSource=1;
            RefreshLanguage();
        }
        private async void OnBoardChanged(object sender,System.Windows.Controls.SelectionChangedEventArgs e){
            if(_applyingDetectedBoard || BoardSelector.SelectedItem is not BoardProfile p || p==BoardProfile.Current)return;
            if(_firmwareBusy || FirmwarePanel.IsBusy){BoardSelector.SelectedItem=BoardProfile.Current;return;}
            BoardSelector.IsEnabled=false;
            try {
                _haptics.SetFirmwareMode(true);
                if(_nanoAuto!=null)await _nanoAuto.SuspendAsync();
                await _comm.EnterFirmwareMode();_comm.Nano.Disconnect();
                BoardProfile.Select(p,!_offline);_nanoAuto?.ReloadForBoard();ApplyBoard();
            } catch(Exception ex){TxtLog.Text=ex.Message;BoardSelector.SelectedItem=BoardProfile.Current;}
            finally{_comm.ExitFirmwareMode();_nanoAuto?.Resume(true);_haptics.SetFirmwareMode(false);BoardSelector.IsEnabled=true;}
        }

        private void RestoreFromTray()
        {
            ShowInTaskbar = true; Show(); WindowState = WindowState.Maximized; Activate();
        }
        public void OpenWindow() => RestoreFromTray();
        private void RequestExit() { _explicitExit = true; Close(); }
        private void OnSessionEnding(object sender, SessionEndingCancelEventArgs e)
        { _sessionEnding = true; _explicitExit = true; }
        private void SavePreferences(AppPreferences next)
        {
            if (_offline)
            { _preferences = next; L.SetLanguage(next.Language); SettingsPanel.SetStatus("Offline preview: settings are not saved."); return; }
            bool registryChanged = next.StartWithWindows != _preferences.StartWithWindows;
            try
            {
                if (registryChanged) StartupRegistration.Apply(next.StartWithWindows, Environment.ProcessPath!);
                _preferencesStore.Save(next);
                _preferences = next.Clone();
                L.SetLanguage(next.Language);
                SettingsPanel.SetStatus(L.T("Impostazioni salvate."));
            }
            catch (Exception ex)
            {
                if (registryChanged)
                    try { StartupRegistration.Apply(_preferences.StartWithWindows, Environment.ProcessPath!); } catch { }
                SettingsPanel.Apply(_preferences);
                SettingsPanel.SetStatus(L.F($"Impossibile salvare le impostazioni: {ex.Message}"));
            }
        }
        private void RefreshLanguage()
        {
            ((System.Windows.Controls.TextBlock)CardClutch.FindName("TxtTitle")).Text = L.T("FRIZIONE");
            ((System.Windows.Controls.TextBlock)CardBrake.FindName("TxtTitle")).Text = _brakeSource==0?"FRENO (INA333)":"FRENO (HX711)";
            ((System.Windows.Controls.TextBlock)CardGas.FindName("TxtTitle")).Text = L.T("ACCELERATORE");
            TxtStatus.Text = _comm.IsConnected ? L.F($"CONNESSO ({_comm.PortName})") : L.T("DISCONNESSO");
            BtnConnect.Content = L.T(_comm.IsConnected ? L.T("DISCONNETTI") : L.T("CONNETTI"));
            LiveScope.InvalidateVisual();
            HapticsPanel.RefreshLanguage();
            FirmwarePanel.RefreshLanguage();
        }

        private async System.Threading.Tasks.Task PrepareFirmware()
        {
            _firmwareBusy = true; _resumeAutoConnect = _autoConnectEnabled;
            _autoConnectEnabled = false; _autoConnectTimer.Stop();
            _haptics.SetFirmwareMode(true);
            SetFirmwareControls(false);
            if (_comm.IsConnected && _isConfigReady)
            {
                var profile = new PedalProfile { BrakeSource=_brakeSource, Name = "Prima aggiornamento firmware", Gas = CardGas.Calibration, Brake = CardBrake.Calibration, Clutch = CardClutch.Calibration, Haptics = HapticsPanel.Settings.Clone() };
                string backupFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRC-X1F-Unified", "firmware-backups");
                Directory.CreateDirectory(backupFolder);
                File.WriteAllText(Path.Combine(backupFolder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), profile.ToJson());
            }
            if(_nanoAuto!=null)await _nanoAuto.SuspendAsync();
            await _comm.Nano.EnterFirmwareMode();
            await _comm.EnterFirmwareMode();
        }
        private void FinishFirmware(bool success)
        {
            _comm.ExitFirmwareMode(); _comm.Nano.ExitFirmwareMode(); _haptics.SetFirmwareMode(false);
            _firmwareBusy = false;
            if(success && FirmwarePanel.LastUploadedNanoPort is string nanoPort)_nanoAuto?.PreferUploadedPort(nanoPort);
            _nanoAuto?.Resume(success);
            SetFirmwareControls(true);
            _autoConnectEnabled = success && _resumeAutoConnect;
            _autoConnectTimer.Start(); RefreshPorts();
            TxtLog.Text = success ? L.T("Firmware verificato. Attendo la connessione della pedaliera.") : L.T("Caricamento non confermato. Riconnessione automatica sospesa; controlla la scheda Firmware.");
        }
        private void SetFirmwareControls(bool enabled)
        {
            SettingsPanel.IsEnabled=BoardSelector.IsEnabled=enabled;
            BtnConnect.IsEnabled = BtnRefreshPorts.IsEnabled = CmbPorts.IsEnabled = BtnSaveEeprom.IsEnabled = BtnLoadProfile.IsEnabled = BtnSaveProfile.IsEnabled = BtnResetDefaults.IsEnabled = HapticsPanel.IsEnabled = enabled;
            CardGas.IsEnabled = CardBrake.IsEnabled = CardClutch.IsEnabled = enabled && _comm.IsConnected && _isConfigReady;
        }

        private void TestHaptic(byte power, ushort duration)
        {
            if (_firmwareBusy) return;
            if (!_comm.HapticConnected) { HapticsPanel.SetStatus("Connetti il controller motore dalla schermata Impostazioni per provare il motore."); return; }
            _haptics.SuspendForManualTest(duration + 150);
            _comm.TriggerHaptic(power, duration);
        }

        private bool _refreshing;
        private int _portTicks;
        private async void RefreshPorts()
        {
            if(_refreshing || _offline || _closing || _firmwareBusy)return;
            _refreshing=true;
            try
            {
                var devices=await Task.Run(FirmwareDevices.Scan);
                if(_closing || _firmwareBusy)return;
                SettingsPanel.ApplyInventory(devices);
                if(CmbPorts.IsDropDownOpen)return;
                var motor=_comm.Nano.PortName;
                var pedal=_comm.PortName;
                var ports=devices.Where(d=>d.Port!=motor && (d.HidCandidate || d.PnpId=="" || d.Port==pedal))
                    .Select(d=>d.Port).ToArray();
                var selected=pedal ?? CmbPorts.SelectedItem as string;
                if(!ports.SequenceEqual(CmbPorts.Items.Cast<string>()))CmbPorts.ItemsSource=ports;
                CmbPorts.SelectedItem=ports.Contains(selected)?selected:ports.Length==1?ports[0]:null;
            }
            catch(Exception ex){AppendDebug("Ricerca COM: "+ex.Message);}
            finally{_refreshing=false;}
        }

        private void OnRefreshPortsClicked(object sender, RoutedEventArgs e)
        {
            RefreshPorts();
        }

        private async void OnConnectClicked(object sender, RoutedEventArgs e)
        {
            if (_comm.IsConnected)
            {
                _autoConnectEnabled = false;
                await System.Threading.Tasks.Task.Run(_comm.Disconnect);
            }
            else
            {
                _autoConnectEnabled = true;
                if (CmbPorts.SelectedItem is string port)
                {
                    await System.Threading.Tasks.Task.Run(() => _comm.Connect(port));
                }
                else
                {
                    await System.Threading.Tasks.Task.Run(() => { if (!_closing && _autoConnectEnabled) _comm.FindAndConnect(); });
                }
            }
        }

        private void OnConnectionChanged(bool connected)
        {
            if (_closing) return;
            Dispatcher.InvokeAsync(() =>
            {
                LiveScope.SetConnected(connected);
                SettingsPanel.SetHardwareConnected(connected);
                _brakeWarningActive = false;
                RefreshPorts();
                if(connected && !_firmwareBusy)_=_nanoAuto?.TryConnectAsync(_comm.PortName);
                if(!connected)FirmwarePanel.SetHidIdentity(null,null);
                FirmwarePanel.SetDeviceInfo(null);
                AppendDebug(connected ? L.F($"Connesso a {_comm.PortName}; lettura tarature e telemetria.") : L.T("Porta seriale disconnessa."));
                CardGas.IsEnabled = CardBrake.IsEnabled = CardClutch.IsEnabled = connected && _isConfigReady;
                if (connected)
                {
                    _isConfigReady = false;
                    Array.Clear(_pedalsLoaded);
                    _packetCount = 0;
                    _lastHzTime = DateTime.Now;
                    PnlStatus.Background = new SolidColorBrush(Color.FromRgb(14, 46, 26));
                    PnlStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(0, 255, 102));
                    DotStatus.Fill = new SolidColorBrush(Color.FromRgb(0, 255, 102));
                    TxtStatus.Text = L.F($"CONNESSO ({_comm.PortName})");
                    TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 102));

                    BtnConnect.Content = L.T("DISCONNETTI");
                    BtnConnect.Background = new SolidColorBrush(Color.FromRgb(60, 20, 20));
                    BtnConnect.Foreground = new SolidColorBrush(Color.FromRgb(255, 100, 100));
                    BtnConnect.BorderBrush = new SolidColorBrush(Color.FromRgb(180, 50, 50));

                    if (!string.IsNullOrEmpty(_comm.PortName))
                    {
                        CmbPorts.SelectedItem = _comm.PortName;
                    }
                }
                else
                {
                    _isConfigReady = false;
                    _pedalsLoaded[0] = false;
                    _pedalsLoaded[1] = false;
                    _pedalsLoaded[2] = false;

                    PnlStatus.Background = new SolidColorBrush(Color.FromRgb(38, 22, 22));
                    PnlStatus.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 60, 0));
                    DotStatus.Fill = new SolidColorBrush(Color.FromRgb(255, 60, 0));
                    TxtStatus.Text = L.T("DISCONNESSO");
                    TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(255, 60, 0));

                    BtnConnect.Content = L.T("CONNETTI");
                    BtnConnect.Background = new SolidColorBrush(Color.FromRgb(14, 61, 36));
                    BtnConnect.Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 102));
                    BtnConnect.BorderBrush = new SolidColorBrush(Color.FromRgb(0, 170, 68));
                    TxtHz.Text = L.T("Telemetria: -- Hz");
                }
            });
        }

        private void OnTelemetryReceived(TelemetryReport report)
        {

            if (_closing) return;
            Dispatcher.InvokeAsync(() =>
            {
                _packetCount++;
                var now = DateTime.Now;
                double elapsedSec = (now - _lastHzTime).TotalSeconds;
                CardGas.UpdateTelemetry(report.RawGas, report.Gas);
                LiveScope.Push(report, _haptics.CurrentSignals);
                CardBrake.UpdateTelemetry(report.RawBrake, report.Brake);
                if (report.HasSensorStatus && !report.BrakeHealthy) CardBrake.ShowSensorFault();
                bool brakeWarning = report.HasSensorStatus && !report.BrakeHealthy;
                if (brakeWarning && !_brakeWarningActive) AppendDebug(L.T("Sensore freno: campioni assenti (uscita a zero)"));
                _brakeWarningActive = brakeWarning;
                CardClutch.UpdateTelemetry(report.RawClutch, report.Clutch);

                if (elapsedSec >= 1.0)
                {
                    double hz = _packetCount / elapsedSec;
                    TxtHz.Text = L.F($"Telemetria: {hz:F0} Hz");
                    _packetCount = 0;
                    _lastHzTime = now;
                }
            });
        }

        private void OnPedalCalibrationReceived(byte pedalIndex, PedalCalibration calib)
        {
            if (_closing || _firmwareBusy) return;
            Dispatcher.InvokeAsync(() =>
            {
                if (pedalIndex == 0) CardGas.SetCalibration(calib);
                else if (pedalIndex == 1) CardBrake.SetCalibration(calib);
                else if (pedalIndex == 2) CardClutch.SetCalibration(calib);

                if (pedalIndex < 3) _pedalsLoaded[pedalIndex] = true;

                if (_pedalsLoaded[0] && _pedalsLoaded[1] && _pedalsLoaded[2])
                {
                    _isConfigReady = true;
                    CardGas.IsEnabled = CardBrake.IsEnabled = CardClutch.IsEnabled = true;
                    TxtLog.Text = L.T("✅ Tarature EEPROM caricate con successo da Arduino Leonardo.");
                }
            });
        }

        private void OnPedalCalibrationChanged(byte pedalIndex, PedalCalibration calib)
        {
            // Invia le modifiche ad Arduino SOLO se siamo connessi e abbiamo già caricato le tarature reali
            if (_comm.IsConnected && _isConfigReady)
            {
                try { _comm.SendPedalCalibration(pedalIndex, calib); }
                catch (ArgumentException ex) { TxtLog.Text = ex.Message; }
            }
        }

        private void OnSaveEepromClicked(object sender, RoutedEventArgs e)
        {
            if (!_comm.IsConnected || !_isConfigReady)
            {
                MessageBox.Show(L.T("Attendi il caricamento delle tarature e connetti Arduino Leonardo prima di salvare in EEPROM."), L.T("Attenzione"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if(!_comm.SaveConfigToEeprom()){TxtLog.Text="Attendi la conferma della scheda.";return;}
            TxtLog.Text = L.T("Comando di scrittura EEPROM inviato ad Arduino Leonardo.");
        }

        private void OnResetDefaultsClicked(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(L.T("Vuoi ripristinare la calibrazione ai valori predefiniti?"), L.T("Ripristino Calibrazione"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (_comm.IsConnected)
                {
                    _isConfigReady = false;
                    Array.Clear(_pedalsLoaded);
                    CardGas.IsEnabled = CardBrake.IsEnabled = CardClutch.IsEnabled = false;
                    _comm.ResetDefaults();
                }
                else
                {
                    CardGas.SetCalibration(PedalCalibration.Defaults(0));
                    CardBrake.SetCalibration(PedalCalibration.Defaults(1));
                    CardClutch.SetCalibration(PedalCalibration.Defaults(2));
                    _isConfigReady = true;
                }
            }
        }

        private void OnSaveProfileClicked(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = L.T("Profilo Pedaliera (*.json)|*.json|Tutti i file (*.*)|*.*"),
                FileName = "Profilo_Pedali.json"
            };

            if (!_isConfigReady) { TxtLog.Text = L.T("Carica le tarature o un profilo prima di salvarlo."); return; }
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var profile = new PedalProfile
                    {
                        BrakeSource = _brakeSource,
                        Name = Path.GetFileNameWithoutExtension(dlg.FileName),
                        Gas = CardGas.Calibration,
                        Brake = CardBrake.Calibration,
                        Clutch = CardClutch.Calibration,
                        Haptics = HapticsPanel.Settings.Clone()
                    };
                    File.WriteAllText(dlg.FileName, profile.ToJson());
                    TxtLog.Text = L.F($"Profilo salvato su: {dlg.FileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L.F($"Errore salvataggio profilo: {ex.Message}"), L.T("Errore"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnLoadProfileClicked(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = L.T("Profilo Pedaliera (*.json)|*.json|Tutti i file (*.*)|*.*")
            };

            if (_comm.IsConnected && !_isConfigReady) { TxtLog.Text = L.T("Attendi le tarature prima di caricare un profilo."); return; }
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string json = File.ReadAllText(dlg.FileName);
                    var profile = PedalProfile.FromJson(json);
                    if (profile != null)
                    {
                        if(BoardProfile.Current.Gray && (profile.Gas.RawMin>1023 || profile.Gas.RawMax>1023 || profile.Clutch.RawMin>1023 || profile.Clutch.RawMax>1023))throw new ArgumentException("Il profilo usa valori ADS1115: per la grigia gas e frizione devono essere nel campo 0–1023.");
                        if(profile.BrakeSource!=_brakeSource)throw new ArgumentException("Il profilo usa una sorgente freno diversa. Seleziona prima INA333/HX711 nelle Impostazioni, poi carica il profilo.");
                        HapticsPanel.Apply(profile.Haptics);
                        if(!_offline)HapticsPanel.Save();
                        CardGas.SetCalibration(profile.Gas);
                        CardBrake.SetCalibration(profile.Brake);
                        CardClutch.SetCalibration(profile.Clutch);

                        if (_comm.IsConnected)
                        {
                            _comm.SendPedalCalibration(0, profile.Gas);
                            _comm.SendPedalCalibration(1, profile.Brake);
                            _comm.SendPedalCalibration(2, profile.Clutch);
                        }
                        if (!_comm.IsConnected) _isConfigReady = true;
                        TxtLog.Text = L.F($"Profilo caricato: {dlg.FileName}");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(L.F($"Errore caricamento profilo: {ex.Message}"), L.T("Errore"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnAckReceived(byte cmd)
        {
            if (_closing) return;
            Dispatcher.InvokeAsync(() =>
            {
                string action = cmd switch
                {
                    0x02 => L.T("Calibrazione asse applicata."),
                    0x03 => L.T("✅ Configurazione salvata permanentemente in EEPROM!"),
                    0x05 => L.T("Configurazione di fabbrica ripristinata."),
                    0x06 => L.T("Comando vibrazione accettato."),
                    _ => L.F($"Comando 0x{cmd:X2} confermato.")
                };
                TxtLog.Text = action;
            });
        }

        private void OnLogMessage(string msg)
        {
            if (_closing) return;
            Dispatcher.InvokeAsync(() =>
            {
                TxtLog.Text = msg;
                AppendDebug(msg);
            });
        }

        private void AppendDebug(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (_debugLines.Count > 0 && _debugLines.Last() == message) return;
            _debugLines.Enqueue(message);
            while (_debugLines.Count > 300) _debugLines.Dequeue();
            DebugLog.Text = string.Join(Environment.NewLine, _debugLines);
            DebugLog.ScrollToEnd();
        }
        private void OnDebugClear(object sender, RoutedEventArgs e) { _debugLines.Clear(); DebugLog.Clear(); }
        private void OnScopeClear(object sender, RoutedEventArgs e) => LiveScope.Clear();
        private void OnScopePauseChanged(object sender, RoutedEventArgs e) { if (LiveScope != null) LiveScope.SetPaused(ScopePaused.IsChecked == true); }
        private void OnScopeTimeChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (LiveScope == null) return;
            LiveScope.Seconds = ScopeTime.SelectedIndex == 0 ? 2 : ScopeTime.SelectedIndex == 2 ? 10 : 5;
            LiveScope.InvalidateVisual();
        }
    }
}