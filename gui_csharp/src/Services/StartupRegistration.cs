using Microsoft.Win32;
using System.IO;

namespace PedalCalibrator3Axis.Services;

public static class StartupRegistration
{
    public const string ValueName = "SRC-X1F Unificato";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static string Command(string executable)
    {
        if (!Path.IsPathFullyQualified(executable) || executable.Contains('"')) throw new ArgumentException("Invalid application path.");
        return "\"" + executable + "\" --autostart";
    }
    public static bool IsEnabled(string executable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue(ValueName) as string, Command(executable), StringComparison.OrdinalIgnoreCase);
    }
    public static void Apply(bool enabled, string executable)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
        if (enabled) key.SetValue(ValueName, Command(executable), RegistryValueKind.String);
        else key.DeleteValue(ValueName, false);
    }
}
