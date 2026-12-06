using PedalCalibrator3Axis.Models;
using PedalHaptics;

namespace PedalCalibrator3Axis.Services;

public static class HapticMixer
{
    public static byte Output(HapticSettings settings, HapticTelemetry? frame, long now)
    {
        if (frame == null || !frame.Running || now < frame.ReceivedAt || now - frame.ReceivedAt > 300 ||
            !double.IsFinite(frame.SpeedKmh) || frame.SpeedKmh < 10 || !double.IsFinite(frame.Brake) || frame.Brake < 0.02 ||
            (settings.Game != "Automatico" && !GameCatalog.Matches(settings.Game, frame.Game))) return 0;
        double abs = settings.AbsEnabled && frame.AbsSupported && frame.AbsActive ? settings.AbsIntensity / 100 : 0;
        // ABS is a short pulse pattern; lock-up uses a slower beat so one motor remains readable.
        if (now % 80 >= 48) abs = 0;
        double wheelLock = 0;
        double threshold = settings.LockThreshold / 100;
        if (settings.LockEnabled && frame.LockSupported && double.IsFinite(frame.LockLevel) && frame.LockLevel >= threshold)
            wheelLock = settings.LockIntensity / 100 * Math.Clamp((frame.LockLevel - threshold) / (1 - threshold), 0.25, 1);
        if (now % 140 >= 105) wheelLock = 0;
        return (byte)Math.Clamp((int)Math.Round(Math.Max(abs, wheelLock) * 255), 0, 255);
    }
}
