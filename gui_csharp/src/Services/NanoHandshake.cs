using System.Diagnostics;
using System.IO;

namespace PedalCalibrator3Axis.Services;

public sealed record NanoIdentity(Version Firmware,int PwmHz)
{
    public ControllerIdentity? Identification {get;init;}
    public static NanoIdentity? Parse(string line)
    {
        var detected=ControllerIdentity.Parse(line);
        if(detected!=null)return detected.Role=="MOTOR" && detected.Family==BoardProfile.Current.Family
            ? new(detected.Firmware,detected.PwmHz){Identification=detected}:null;
        var parts=line.Trim().Split(',');
        if(parts.Length!=3 || !parts[0].StartsWith(BoardProfile.Current.DualLeonardo?"SRC_MOTOR:":"SRC_NANO:",StringComparison.Ordinal) || parts[1]!="D9" ||
            !Version.TryParse(parts[0][(BoardProfile.Current.DualLeonardo?10:9)..],out var version) || version.Major!=3 ||
            !int.TryParse(parts[2],out int pwm) || pwm!=20000)return null;
        return new(version,pwm);
    }
}
public static class NanoHandshake
{
    public const int TimeoutMs=10000;
    public const int StartupQuietMs=8000;
    public static NanoIdentity? Wait(Func<string> read,Action ping,Func<bool> cancelled,Func<long>? elapsed=null)
    {
        // Do not feed ASCII into an old bootloader: serial traffic can keep it awake.
        var timer=Stopwatch.StartNew();elapsed??=()=>timer.ElapsedMilliseconds;long nextPing=BoardProfile.Current.DualLeonardo ? 0 : StartupQuietMs;
        while(elapsed()<TimeoutMs)
        {
            if(cancelled())return null;
            if(elapsed()>=nextPing){ping();nextPing=elapsed()+300;}
            try {
                string line=read().Trim();
                if(line=="SRC_NANO:FAULT")throw new IOException("Watchdog Nano intervenuto: scollega e ricollega il Nano prima di riprovare.");
                var found=ControllerIdentity.Parse(line);
                if(found?.Role=="MOTOR" && found.Family!=BoardProfile.Current.Family)throw new IOException($"Rilevato {found.Label} · vibrazione: famiglia diversa dalla selezione. Collega prima il controller HID corrispondente o seleziona la famiglia corretta.");
                var identity=NanoIdentity.Parse(line);if(identity!=null)return identity;
            } catch(TimeoutException) { }
        }
        return null;
    }
}
