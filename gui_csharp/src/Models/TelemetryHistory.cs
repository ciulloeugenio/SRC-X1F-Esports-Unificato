namespace PedalCalibrator3Axis.Models;

public readonly record struct PedalSample(double Time, double Gas, double Brake, double Clutch, double? Abs = null, double? WheelLock = null);

public sealed class TelemetryHistory
{
    private readonly Queue<PedalSample> _samples = new();
    public bool Paused { get; set; }
    public int Count => _samples.Count;
    public double LastTime { get; private set; }
    public void Add(TelemetryReport report, double time, HapticSignals? signals = null, long? now = null)
    {
        if (Paused) return;
        if (_samples.Count > 0 && time < LastTime) Clear();
        LastTime = time;
        bool fresh = signals?.IsFresh(now ?? Environment.TickCount64) == true;
        _samples.Enqueue(new(time, Math.Clamp(report.Gas / 32767.0, 0, 1), Math.Clamp(report.Brake / 32767.0, 0, 1), Math.Clamp(report.Clutch / 32767.0, 0, 1), fresh ? signals!.Abs : null, fresh ? signals!.WheelLock : null));
        while (_samples.Count > 1000 || _samples.Count > 1 && time - _samples.Peek().Time > 10) _samples.Dequeue();
    }
    public PedalSample[] Window(double seconds) => _samples.Where(x => x.Time >= LastTime - seconds).ToArray();
    public void Clear() { _samples.Clear(); LastTime = 0; }
}
