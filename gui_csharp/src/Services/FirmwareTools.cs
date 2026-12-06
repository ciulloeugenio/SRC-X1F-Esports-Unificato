using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace PedalCalibrator3Axis.Services;

public static class FirmwareTools
{
    public static string Version => Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
    public static byte[] Resource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Firmware." + name)
            ?? throw new FileNotFoundException(L.T("Risorsa firmware mancante: ricompilare con scripts/build.ps1."));
        using var memory = new MemoryStream(); stream.CopyTo(memory); return memory.ToArray();
    }
    public static string Extract(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, name); byte[] bytes = Resource(name);
        if (!File.Exists(path) || !SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(SHA256.HashData(bytes))) File.WriteAllBytes(path, bytes);
        return path;
    }
    public static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRC-X1F-Unified", "FirmwareTools", Version);
}
