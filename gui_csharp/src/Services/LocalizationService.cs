using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace PedalCalibrator3Axis.Services;

public static class LocalizationService
{
    public static LocalizationState State { get; } = new();
    public static readonly string[] Languages = { "en", "it", "de", "fr", "es" };
    public static readonly string[] LanguageNames = { "English", "Italiano", "Deutsch", "Français", "Español" };
    private static readonly Dictionary<string, Dictionary<string, string>> Catalog = Load();
    public static string Language { get; private set; } = "en";
    public static event Action? Changed;
    public static IReadOnlyDictionary<string, Dictionary<string, string>> Entries => Catalog;
    private static Dictionary<string, Dictionary<string, string>> Load()
    {
        using var stream = typeof(LocalizationService).Assembly.GetManifestResourceStream("Localization.catalog.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)!;
    }
    public static string ResourceKey(string source) => "Loc." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..16];
    public static string T(string source) => Catalog.TryGetValue(source, out var row) && row.TryGetValue(Language, out var value) ? value : source;
    public static string F(FormattableString value) => string.Format(CultureInfo.CurrentCulture, T(value.Format), value.GetArguments());
    public static void SetLanguage(string language)
    {
        Language = Languages.Contains(language) ? language : "en";
        var culture = CultureInfo.GetCultureInfo(Language);
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        // Numeric editing and the wire protocol retain their existing invariant contracts.
        if (Application.Current != null)
            foreach (var row in Catalog) Application.Current.Resources[ResourceKey(row.Key)] = T(row.Key);
        State.Notify();
        Changed?.Invoke();
    }
}

public sealed class LocalizationState : System.ComponentModel.INotifyPropertyChanged
{
    public string Language => L.Language;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    internal void Notify() => PropertyChanged?.Invoke(this, new(nameof(Language)));
}
