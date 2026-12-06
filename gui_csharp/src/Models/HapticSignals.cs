using PedalHaptics;

namespace PedalCalibrator3Axis.Models;

// Simulator signals, independent of effect enable switches and motor pulse generation.
public sealed record HapticSignals(long UpdatedAt, double? Abs, double? WheelLock)
{
    public static readonly HapticSignals Empty = new(0, null, null);
    public bool IsFresh(long now) => now >= UpdatedAt && now - UpdatedAt <= 300;
    public static HapticSignals Capture(HapticSettings settings, HapticTelemetry? frame, long now)
    {
        if (frame == null || !frame.Running || now < frame.ReceivedAt || now - frame.ReceivedAt > 300 ||
            !GameCatalog.Matches(settings.Game, frame.Game)) return new(now, null, null);
        return new(now, frame.AbsSupported ? (frame.AbsActive ? 1d : 0d) : null,
            frame.LockSupported && double.IsFinite(frame.LockLevel) ? Math.Clamp(frame.LockLevel, 0, 1) : null);
    }
}
