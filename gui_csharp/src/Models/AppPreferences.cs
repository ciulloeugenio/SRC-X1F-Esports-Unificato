using System.IO;
using System.Text.Json;

namespace PedalCalibrator3Axis.Models;

public sealed class AppPreferences
{
    public string Language { get; set; } = "it";
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool CloseToTray { get; set; }
    public AppPreferences Clone() => (AppPreferences)MemberwiseClone();
    public void Normalize()
    {
        if (Language is not ("en" or "it" or "de" or "fr" or "es")) Language = "it";
    }
}

public sealed class PreferencesStore
{
    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRC-X1F-Unified", "settings.json");
    private readonly string _path;
    public PreferencesStore(string? path = null) => _path = path ?? DefaultPath;
    public AppPreferences Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(_path)) ?? new();
            settings.Normalize(); return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }
    public void Save(AppPreferences settings)
    {
        settings.Normalize();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        string temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, _path, true);
    }
}
