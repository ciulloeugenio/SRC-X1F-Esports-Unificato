using GameReaderCommon;
using SimHub.Plugins;
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Windows.Media;
using PedalHaptics;

namespace PedalHaptics.SimHub;

[PluginName("SRC Pedals ABS + Wheel Lock")]
[PluginAuthor("SRC Pedals")]
[PluginDescription("Invia ABS e bloccaggio ruote al calibratore SRC Pedals, senza aprire la porta COM.")]
public sealed class PedalBridgePlugin : IPlugin, IDataPlugin
{
    public PluginManager PluginManager { get; set; }
    public string LeftMenuTitle => "SRC Pedals";
    public ImageSource PictureIcon => null;
    private UdpClient _udp;
    private readonly int _port;
    public PedalBridgePlugin() : this(BridgePacket.Port) { }
    internal PedalBridgePlugin(int port) { _port = port; }
    private DateTime _lastSend;
    private readonly double[] _rollingFactor = new double[4];
    private string _carKey = "";
    public void Init(PluginManager pluginManager) { _udp = new UdpClient(AddressFamily.InterNetwork); _udp.Client.Blocking = false; }
    public void DataUpdate(PluginManager pluginManager, ref GameData data)
    {
        if (_udp == null || (DateTime.UtcNow - _lastSend).TotalMilliseconds < 15) return;
        _lastSend = DateTime.UtcNow;
        try
        {
            var value = new HapticTelemetry { Game = data.GameName ?? "SimHub", Running = data.GameRunning && !data.GamePaused && !data.GameInMenu && !data.GameReplay };
            if (data.NewData != null)
            {
                var normalized = data.NewData;
                var caps = pluginManager.GameManager.GetFeedbackCapabilities(true);
                var feedback = normalized.FeedbackData;
                value.Running &= !normalized.IsGameReplay && !normalized.Spectating;
                value.SpeedKmh = Math.Abs(normalized.SpeedKmh);
                value.Brake = Math.Max(0, Math.Min(1, normalized.Brake / 100.0));
                value.AbsSupported = caps != null && caps.ABSActive;
                value.AbsActive = value.AbsSupported && normalized.ABSActive > 0;
                string car = data.GameName + "|" + normalized.CarId;
                if (car != _carKey) { Array.Clear(_rollingFactor, 0, 4); _carKey = car; }
                if (feedback != null && caps != null && value.Running)
                {
                    if (caps.WheelsLockDirectMode && feedback.WheelLock != null && feedback.WheelLock.Length == 4)
                    {
                        value.LockSupported = feedback.WheelLock.All(x => !double.IsNaN(x) && !double.IsInfinity(x) && x >= 0 && x <= 1);
                        if (value.LockSupported) value.LockLevel = feedback.WheelLock.Max();
                    }
                    else if (caps.WheelsSpeed || caps.WheelsRPS)
                    {
                        double[] wheels = caps.WheelsSpeed ? feedback.WheelSpeed : feedback.WheelRPS;
                        double speed = value.SpeedKmh / 3.6;
                        if (wheels != null && wheels.Length == 4 && wheels.All(x => !double.IsNaN(x) && !double.IsInfinity(x)))
                        {
                            // Learn the rolling conversion while coasting; no hardcoded tyre radius or unit assumption.
                            if (value.Brake < 0.02 && speed > 5)
                                for (int i = 0; i < 4; i++) if (Math.Abs(wheels[i]) > 0.1)
                                {
                                    double factor = speed / Math.Abs(wheels[i]);
                                    _rollingFactor[i] = _rollingFactor[i] == 0 ? factor : _rollingFactor[i] * 0.98 + factor * 0.02;
                                }
                            value.LockSupported = _rollingFactor.All(x => x > 0);
                            value.LockEstimated = true;
                            if (value.LockSupported) value.LockLevel = WheelLockEstimator.FromWheelSpeeds(speed, wheels.Select((x, i) => Math.Abs(x) * _rollingFactor[i]).ToArray());
                        }
                    }
                }
            }
            byte[] packet = BridgePacket.Encode(value);
            _udp.Send(packet, packet.Length, new IPEndPoint(IPAddress.Loopback, _port));
        }
        catch { /* Never interrupt the SimHub game-data loop. The receiver expires stale packets. */ }
    }
    public void End(PluginManager pluginManager) { _udp?.Dispose(); _udp = null; }
}
