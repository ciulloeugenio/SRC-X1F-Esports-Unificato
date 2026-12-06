using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using PedalHaptics;

namespace PedalCalibrator3Axis.Services;

// Reads the published IRSDK shared-memory layout. No process injection or disk telemetry needed.
public sealed class IRacingTelemetryReader : IDisposable
{
    private MemoryMappedFile? _map;
    private MemoryMappedViewAccessor? _view;
    private readonly string _mapName;
    private long _retryAt;
    public IRacingTelemetryReader(string mapName = "Local\\IRSDKMemMapFileName") { _mapName = mapName; }
    private int _lastTick = -1;
    private int _variableTable = -1;
    private readonly Dictionary<string, Variable> _variables = new();
    private sealed record Variable(int Type, int Offset, int Count, string Unit);
    public HapticTelemetry? Poll(long now)
    {
        try
        {
            if (_view == null)
            {
                if (now < _retryAt) return null;
                _retryAt = now + 1000;
                _map = MemoryMappedFile.OpenExisting(_mapName, MemoryMappedFileRights.Read);
                _view = _map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            }
            var view = _view;
            if ((view.ReadInt32(4) & 1) == 0) { Dispose(); return null; }
            int count = view.ReadInt32(24), table = view.ReadInt32(28), buffers = view.ReadInt32(32), length = view.ReadInt32(36);
            if (count < 1 || count > 4096 || buffers < 1 || buffers > 4 || length < 1 || length > 1048576 || table < 0 || (long)table + count * 144 > view.Capacity)
                throw new InvalidDataException("Header IRSDK non valido.");
            if (_variableTable != table || _variables.Count != count)
            {
                _variables.Clear();
                for (int i = 0; i < count; i++)
                {
                    long at = table + i * 144;
                    byte[] name = new byte[32], unit = new byte[32];
                    view.ReadArray(at + 16, name, 0, 32); view.ReadArray(at + 112, unit, 0, 32);
                    _variables[Text(name)] = new Variable(view.ReadInt32(at), view.ReadInt32(at + 4), view.ReadInt32(at + 8), Text(unit));
                }
                _variableTable = table;
            }
            int buffer = 0, tick = int.MinValue;
            for (int i = 0; i < buffers; i++) { int value = view.ReadInt32(48 + i * 16); if (value > tick) { tick = value; buffer = i; } }
            if (tick == _lastTick) return null;
            int offset = view.ReadInt32(52 + buffer * 16);
            if (offset < 0 || (long)offset + length > view.Capacity) throw new InvalidDataException("Buffer IRSDK non valido.");
            byte[] snapshot = new byte[length]; view.ReadArray(offset, snapshot, 0, length);
            if (view.ReadInt32(48 + buffer * 16) != tick) return null; // Writer advanced during the copy.
            _lastTick = tick;
            double? Read(string name)
            {
                if (!_variables.TryGetValue(name, out var variable) || variable.Count < 1) return null;
                int size = variable.Type is 0 or 1 ? 1 : variable.Type == 5 ? 8 : 4;
                if (variable.Offset < 0 || variable.Offset + size > snapshot.Length) return null;
                return variable.Type switch {
                    1 => snapshot[variable.Offset] == 0 ? 0 : 1,
                    2 or 3 => BitConverter.ToInt32(snapshot, variable.Offset),
                    4 => BitConverter.ToSingle(snapshot, variable.Offset),
                    5 => BitConverter.ToDouble(snapshot, variable.Offset), _ => null
                };
            }
            double speed = Math.Abs(Read("Speed") ?? 0);
            string[] names = { "LFspeed", "RFspeed", "LRspeed", "RRspeed" };
            bool wheelsAvailable = names.All(name => Read(name).HasValue && _variables[name].Unit == "m/s");
            bool driving = Read("IsOnTrackCar") == 1 && Read("IsReplayPlaying") != 1;
            return new HapticTelemetry {
                Game = "iRacing", Source = "iRacing SDK", ReceivedAt = now, Running = driving,
                AbsSupported = Read("BrakeABSactive").HasValue, AbsActive = Read("BrakeABSactive") == 1,
                SpeedKmh = speed * 3.6, Brake = Math.Clamp(Read("Brake") ?? Read("BrakeRaw") ?? 0, 0, 1),
                LockSupported = wheelsAvailable, LockEstimated = wheelsAvailable,
                LockLevel = wheelsAvailable ? WheelLockEstimator.FromWheelSpeeds(speed, names.Select(name => Read(name)!.Value).ToArray()) : 0
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        { Dispose(); return null; }
    }
    private static string Text(byte[] bytes) => Encoding.ASCII.GetString(bytes).TrimEnd('\0');
    public void Dispose() { _view?.Dispose(); _view = null; _map?.Dispose(); _map = null; _lastTick = -1; _variableTable = -1; _variables.Clear(); }
}
