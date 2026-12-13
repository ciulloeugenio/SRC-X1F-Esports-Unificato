using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PedalCalibrator3Axis.Models;

namespace PedalCalibrator3Axis.Controls;

public partial class HapticSettingsControl : UserControl
{
    public sealed class SavedPreferences
    {
        public double ManualPower { get; set; } = 180;
        public string SelectedGame { get; set; } = "Automatico";
        public Dictionary<string, HapticSettings> Profiles { get; set; } = new();
    }
    private bool _loading = true;
    private string _selected = "Automatico";
    private readonly Dictionary<string, HapticSettings> _profiles = new();
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly string SettingsPath;
    private static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRC-X1F-Unified", "haptics.json");
    public event Action<HapticSettings>? SettingsChanged;
    public event Action<byte, ushort>? TestRequested;
    public HapticSettings Settings { get; private set; } = new();
    public HapticSettingsControl() : this(null) { }
    public HapticSettingsControl(string? path)
    {
        SettingsPath = path ?? DefaultPath;
        InitializeComponent();
        GameSelector.ItemsSource = GameCatalog.Names;
        try
        {
            if (File.Exists(SettingsPath))
            {
                var stored = JsonSerializer.Deserialize<SavedPreferences>(File.ReadAllText(SettingsPath));
                if (stored != null)
                {
                    ManualHapticPower.Value = Math.Clamp(stored.ManualPower, 0, 255);
                    foreach (var item in stored.Profiles ?? new())
                    {
                        if (item.Value == null || item.Key != item.Value.Game) continue;
                        try { item.Value.Validate(); }
                        catch (ArgumentException) { continue; }
                        _profiles[item.Key] = item.Value;
                    }
                    _selected = stored.SelectedGame ?? "Automatico";
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or ArgumentException or UnauthorizedAccessException) { _profiles.Clear(); }
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); Save(); };
        Apply(_profiles.TryGetValue(_selected, out var settings) ? settings : new HapticSettings());
    }
    public void Apply(HapticSettings settings)
    {
        settings.Validate(); _loading = true;
        Settings = settings.Clone(); _selected = settings.Game;
        GameSelector.SelectedItem = settings.Game;
        SourceSelector.SelectedIndex = settings.Source == "iRacing" ? 1 : settings.Source == "SimHub" ? 2 : 0;
        AbsEnabled.IsChecked = settings.AbsEnabled; LockEnabled.IsChecked = settings.LockEnabled;
        AbsPower.Value = settings.AbsIntensity; LockPower.Value = settings.LockIntensity; LockThreshold.Value = settings.LockThreshold;
        _loading = false; Labels(); SettingsChanged?.Invoke(Settings.Clone());
    }
    private void Labels()
    {
        AbsValue.Text = L.F($"Intensità ABS: {AbsPower.Value:0}%");
        LockValue.Text = L.F($"Intensità bloccaggio: {LockPower.Value:0}%");
        ThresholdValue.Text = L.F($"Soglia di attivazione bloccaggio: {LockThreshold.Value:0}% di perdita di rotolamento");
    }
    public void RefreshLanguage()
    {
        Labels();
        ManualPowerValue.Text = L.F($"Test manuale · potenza {ManualHapticPower.Value / 2.55:0}%");
        bool loading = _loading; _loading = true;
        GameSelector.Items.Refresh();
        _loading = loading;
    }
    private void OnGameChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || GameSelector.SelectedItem is not string game) return;
        _profiles[_selected] = Settings.Clone();
        Apply(_profiles.TryGetValue(game, out var settings) ? settings : new HapticSettings { Game = game });
        _saveTimer.Stop(); _saveTimer.Start();
    }
    private void OnChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        Settings = new HapticSettings {
            Game = _selected, Source = SourceSelector.SelectedIndex == 1 ? "iRacing" : SourceSelector.SelectedIndex == 2 ? "SimHub" : "Auto",
            AbsEnabled = AbsEnabled.IsChecked == true, LockEnabled = LockEnabled.IsChecked == true,
            AbsIntensity = AbsPower.Value, LockIntensity = LockPower.Value, LockThreshold = LockThreshold.Value
        };
        Labels(); SettingsChanged?.Invoke(Settings.Clone());
        _saveTimer.Stop(); _saveTimer.Start();
    }
    private void OnTestAbs(object sender, RoutedEventArgs e) => TestRequested?.Invoke((byte)Math.Round(AbsPower.Value * 2.55), 250);
    private void OnTestLock(object sender, RoutedEventArgs e) => TestRequested?.Invoke((byte)Math.Round(LockPower.Value * 2.55), 250);
    private void OnManualTest(object sender, RoutedEventArgs e) => TestRequested?.Invoke((byte)ManualHapticPower.Value, 250);
    private void OnManualPowerChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loading) { _saveTimer.Stop(); _saveTimer.Start(); }
        if (ManualPowerValue != null) ManualPowerValue.Text = L.F($"Test manuale · potenza {e.NewValue / 2.55:0}%");
    }
    public void SetStatus(string status) => TelemetryStatus.Text = status;
    public void Save()
    {
        _saveTimer.Stop();
        _profiles[_selected] = Settings.Clone();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath + ".tmp", JsonSerializer.Serialize(new SavedPreferences { ManualPower = ManualHapticPower.Value, SelectedGame = _selected, Profiles = _profiles }, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(SettingsPath + ".tmp", SettingsPath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { TelemetryStatus.Text = L.T("Impostazioni non salvate: ") + ex.Message; }
    }
}
