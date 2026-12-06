using System.Management;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PedalCalibrator3Axis.Services;

public sealed record FirmwareDevice(string Port, string Caption, string PnpId, string Location, string Vid, string Pid)
{
    public bool IsBootloader => (Vid is "1B4F" && Pid is "9205") || (Vid is "2341" or "2A03" && Pid is "0036" or "0037");
    public bool IsSupported => (Vid == "2371" && Pid is "8067" or "8068") || IsBootloader || (Vid == "1B4F" && Pid == "9206") ||
        (Vid is "2341" or "2A03" && Pid is "8036" or "8037") || (Vid == "16D0" && Pid == "0D66");
    public bool IsBluetooth => PnpId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase);
    public bool IsNanoCandidate => !IsSupported && !IsBluetooth;
    public override string ToString() => $"{Port} · {Caption} {(IsBootloader ? "[BOOTLOADER]" : IsSupported ? "[Leonardo/32U4]" : Vid == "0403" ? "[FTDI - porta Nano possibile]" : Vid is "1A86" or "10C4" ? "[USB seriale - porta Nano possibile]" : "")}";
}

public static class FirmwareDevices
{
    [StructLayout(LayoutKind.Sequential)] private struct PropertyKey { public Guid Format; public uint Id; }
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern uint CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern uint CM_Get_DevNode_PropertyW(uint node, ref PropertyKey key, out uint type, byte[] data, ref uint size, uint flags);
    [DllImport("cfgmgr32.dll")] private static extern uint CM_Get_Parent(out uint parent, uint node, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern uint CM_Get_Device_IDW(uint node, StringBuilder id, uint length, uint flags);
    public static IReadOnlyList<FirmwareDevice> List()
    {
        var devices = new List<FirmwareDevice>();
        string[] ports = SerialPort.GetPortNames();
        try {
        // FTDI COM interfaces commonly live under FTDIBUS, not USB.
        using var search = new ManagementObjectSearcher("SELECT Caption, PNPDeviceID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode = 0 AND Caption LIKE '%(COM%'");
        search.Options.Timeout = TimeSpan.FromSeconds(3);
        foreach (ManagementObject item in search.Get())
        {
            string caption = item["Caption"]?.ToString() ?? "", id = item["PNPDeviceID"]?.ToString() ?? "";
            var port = Regex.Match(caption, @"\((COM\d+)\)", RegexOptions.IgnoreCase);
            if (!port.Success) continue;
            string vid = Regex.Match(id, "VID_([0-9A-F]{4})", RegexOptions.IgnoreCase).Groups[1].Value.ToUpperInvariant();
            string pid = Regex.Match(id, "PID_([0-9A-F]{4})", RegexOptions.IgnoreCase).Groups[1].Value.ToUpperInvariant();
            devices.Add(new(port.Groups[1].Value.ToUpperInvariant(), caption, id, Location(id), vid, pid));
        }
        } catch (ManagementException) { }
          catch (System.Runtime.InteropServices.COMException) { }
          catch (UnauthorizedAccessException) { }
        return MergePorts(ports,devices);
    }
    // Windows' serial-port inventory is authoritative even when WMI metadata is absent.
    public static IReadOnlyList<FirmwareDevice> MergePorts(IEnumerable<string> ports,IEnumerable<FirmwareDevice> metadata)
    {
        var details=metadata.GroupBy(x=>x.Port,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);
        return ports.Where(p=>Regex.IsMatch(p,@"^COM\d+$",RegexOptions.IgnoreCase)).Select(p=>p.ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p=>details.TryGetValue(p,out var device)?device:new FirmwareDevice(p,"Porta seriale Windows (identità da verificare)","","","",""))
            .OrderBy(x=>int.Parse(x.Port[3..])).ToArray();
    }
    private static string Location(string id)
    {
        if (CM_Locate_DevNodeW(out uint node, id, 0) != 0) return "";
        var key = new PropertyKey { Format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 37 };
        for (int level = 0; level < 3; level++)
        {
            var currentId = new StringBuilder(512);
            if (CM_Get_Device_IDW(node, currentId, 512, 0) != 0) break;
            byte[] buffer = new byte[8192]; uint size = (uint)buffer.Length;
            if (CM_Get_DevNode_PropertyW(node, ref key, out _, buffer, ref size, 0) == 0)
            {
                string first = Encoding.Unicode.GetString(buffer, 0, (int)size).Split('\0')[0];
                if (first.Length > 0) return Regex.Replace(first, @"#USBMI\([^)]*\).*$", "", RegexOptions.IgnoreCase);
            }
            if (CM_Get_Parent(out uint parent, node, 0) != 0) break;
            node = parent;
        }
        return "";
    }
    public static FirmwareDevice? MatchBootloader(FirmwareDevice selected, IReadOnlyList<FirmwareDevice> devices)
    {
        if (string.IsNullOrEmpty(selected.Location)) return null;
        var matches = devices.Where(x => x.IsBootloader && string.Equals(x.Location, selected.Location, StringComparison.OrdinalIgnoreCase)).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }
}
