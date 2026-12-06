using System.Net;
using System.Net.Sockets;
using PedalCalibrator3Axis.Models;
using PedalHaptics;

namespace PedalCalibrator3Axis.Services;

public sealed class HapticService : IDisposable
{
    private readonly PedalComm _comm;
    private readonly CancellationTokenSource _cancel = new();
    private readonly IRacingTelemetryReader _iracing = new();
    private UdpClient? _udp;
    private HapticTelemetry? _bridgeFrame, _nativeFrame;
    private HapticSettings _settings = new();
    private readonly object _gate = new();
    private long _manualUntil;
    private readonly object _outputGate = new();
    private bool _disposed;
    private bool _firmwareMode;
    private HapticSignals _signals = HapticSignals.Empty;
    public HapticSignals CurrentSignals => Volatile.Read(ref _signals);
    public void SetFirmwareMode(bool enabled)
    {
        lock (_outputGate)
        {
            _firmwareMode = enabled;
            if (enabled && _comm.HapticConnected) _comm.TriggerHaptic(0, 0);
        }
    }
    public event Action<string>? StatusChanged;
    public HapticService(PedalComm comm) { _comm = comm; }
    public void Configure(HapticSettings settings) { settings.Validate(); lock (_gate) _settings = settings.Clone(); }
    public void SuspendForManualTest(int milliseconds = 400) => Interlocked.Exchange(ref _manualUntil, Environment.TickCount64 + milliseconds);
    public void Start()
    {
        try { _udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, BridgePacket.Port)); _ = Receive(); }
        catch (SocketException) { StatusChanged?.Invoke(L.T("Porta del collegamento SimHub occupata; iRacing diretto resta disponibile.")); }
        _ = Run();
    }
    private async Task Receive()
    {
        try
        {
            while (!_cancel.IsCancellationRequested && _udp != null)
            {
                var packet = await _udp.ReceiveAsync(_cancel.Token);
                if (!IPAddress.IsLoopback(packet.RemoteEndPoint.Address)) continue;
                try { var frame = BridgePacket.Decode(packet.Buffer); frame.ReceivedAt = Environment.TickCount64; lock (_gate) _bridgeFrame = frame; }
                catch (ArgumentException) { }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException) { }
    }
    private async Task Run()
    {
        byte previous = 0; long lastSend = 0, lastStatus = 0;
        try
        {
            while (!_cancel.IsCancellationRequested)
            {
                long now = Environment.TickCount64;
                var native = _iracing.Poll(now); if (native != null) _nativeFrame = native;
                HapticSettings settings; HapticTelemetry? bridge;
                lock (_gate) { settings = _settings.Clone(); bridge = _bridgeFrame; }
                bool Fresh(HapticTelemetry? frame) => frame != null && now - frame.ReceivedAt <= 300;
                // SimHub can expose lock-up when the direct iRacing car does not expose wheel speeds.
                HapticTelemetry? frame = settings.Source == "iRacing" ? _nativeFrame : settings.Source == "SimHub" ? bridge :
                    Fresh(bridge) && bridge!.Running ? bridge : _nativeFrame;
                byte output = HapticMixer.Output(settings, frame, now);
                Volatile.Write(ref _signals, HapticSignals.Capture(settings, frame, now));
                lock (_outputGate)
                {
                if (_disposed) break;
                if (_firmwareMode || !_comm.HapticConnected) { previous = 0; lastSend = 0; }
                else if (now >= Interlocked.Read(ref _manualUntil) && (output != previous || output > 0 && now - lastSend >= 75))
                {
                    // Firmware 1.3 already supports this command. A 160 ms lease prevents stuck motors.
                    _comm.TriggerHaptic(output, output == 0 ? (ushort)0 : (ushort)160);
                    previous = output; lastSend = now;
                }
                }
                if (now - lastStatus >= 250)
                {
                    string status = !Fresh(frame) ? L.T("In attesa del gioco · iRacing diretto o SimHub") : !frame!.Running ? L.F($"{frame.Game}: pausa / menu / replay") :
                        L.F($"{frame.Game} · {frame.Source} · ABS: {L.T(frame.AbsSupported ? (frame.AbsActive ? "ATTIVO" : "disponibile") : "non esposto")} · Bloccaggio: {L.T(frame.LockSupported ? (frame.LockEstimated ? "stimato" : "disponibile") : "non esposto")} · Motore {output * 100 / 255}%");
                    StatusChanged?.Invoke((_comm.HapticConnected ? "" : L.T("Controller motore non connesso · ")) + status); lastStatus = now;
                }
                await Task.Delay(15, _cancel.Token);
            }
        }
        catch (OperationCanceledException) { }
        finally { _iracing.Dispose(); }
    }
    public void Dispose()
    {
        lock (_outputGate)
        {
            _disposed = true; _cancel.Cancel(); _udp?.Dispose();
            Volatile.Write(ref _signals, HapticSignals.Empty);
            if (_comm.HapticConnected) _comm.TriggerHaptic(0, 0);
        }
    }
}
