using System;
using System.Diagnostics;
using System.IO.Ports;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PedalCalibrator3Axis.Models;

namespace PedalCalibrator3Axis.Services;

public sealed class PedalComm : IDisposable
{
    private readonly object _gate = new();
    private SerialPort? _serial;
    private CancellationTokenSource? _cancel;
    private int _connecting;
    private int _discovering;
    private bool _disposed;
    private bool _maintenance;
    private readonly bool[] _loaded = new bool[3];
    private long _lastReceive;
    private CalibrationSave _save=new();
    public bool IsConnected { get { lock (_gate) return _serial?.IsOpen == true; } }
    public string? PortName { get { lock (_gate) return _serial?.PortName; } }
    public bool AllConfigsLoaded { get { lock (_gate) return _loaded.All(x => x); } }
    public NanoComm Nano { get; } = new();
    public event Action<byte>? BrakeSourceReceived;
    public event Action<TelemetryReport>? TelemetryReceived;
    public event Action<byte, PedalCalibration>? PedalCalibrationReceived;
    public event Action<byte>? AckReceived;
    public event Action<string>? LogMessage;
    public event Action<bool>? ConnectionChanged;
    public event Action<DeviceInfo>? DeviceInfoReceived;
    public Func<ControllerIdentity,string,Task>? PrepareIdentifiedBoardAsync {get;set;}
    public ControllerIdentity? Identity {get;private set;}
    private void Log(string message) => LogMessage?.Invoke(message);
    private string[] CandidatePorts()
    {
        try
        {
            var motor=Nano.PortName;
            return FirmwareDevices.Scan().Where(d=>d.HidCandidate && d.Port!=motor)
                .OrderByDescending(d=>d.SharedPid).Select(d=>d.Port).ToArray();
        }
        catch(Exception ex){Log("Ricerca porte HID: "+ex.Message);return Array.Empty<string>();}
    }
    public bool FindAndConnect()
    {
        if (Interlocked.Exchange(ref _discovering, 1) != 0) return false;
        try { foreach (string port in CandidatePorts()) { if (IsConnected || Connect(port)) return true; } return false; }
        finally { Volatile.Write(ref _discovering, 0); }
    }
    public bool Connect(string portName)
    {
        if (Interlocked.Exchange(ref _connecting, 1) != 0) return false;
        SerialPort? port = null;
        try
        {
            lock (_gate) { if (_disposed || _maintenance || _serial != null) return false; }
            port = new SerialPort(portName, 115200) { ReadTimeout = 100, WriteTimeout = 200, DtrEnable = true };
            port.Open();
            var parser = new PacketCodec();
            bool identified = false;
            var timer = Stopwatch.StartNew();
            long nextPing = 0;
            while (timer.ElapsedMilliseconds < 1800 && !identified)
            {
                if (timer.ElapsedMilliseconds >= nextPing)
                {
                    byte[] ping = PacketCodec.Encode(0x08, Array.Empty<byte>());
                    port.Write(ping, 0, ping.Length); nextPing += 300;
                }
                try { parser.Feed((byte)port.ReadByte(), (cmd, data) => identified |= cmd == 0x08 && data.SequenceEqual(new byte[] { 0xAA, 0x58 })); }
                catch (TimeoutException) { parser.Reset(); }
            }
            if (!identified) { Log(L.F($"{portName}: protocollo pedaliera non riconosciuto.")); return false; }
            ControllerIdentity? board=null;timer.Restart();nextPing=0;parser.Reset();
            while(timer.ElapsedMilliseconds<1600 && board==null) {
                if(timer.ElapsedMilliseconds>=nextPing){var probe=PacketCodec.Encode(0x0E,Array.Empty<byte>());port.Write(probe,0,probe.Length);nextPing+=250;}
                try{parser.Feed((byte)port.ReadByte(),(cmd,data)=>{if(cmd==0x0E){var found=ControllerIdentity.Parse(data);if(found?.Role=="HID")board=found;}});}
                catch(TimeoutException){parser.Reset();}
            }
            if(board==null){Log("Firmware precedente o identità non riconosciuta: scegli il modello e aggiorna dalla scheda Firmware.");return false;}
            lock(_gate){if(_disposed||_maintenance)return false;}
            if(PrepareIdentifiedBoardAsync!=null)PrepareIdentifiedBoardAsync(board,portName).GetAwaiter().GetResult();
            else if(board.Family!=BoardProfile.Current.Family){Log("Famiglia diversa dalla selezione corrente.");return false;}
            CancellationToken token;
            lock (_gate)
            {
                if (_disposed || _maintenance) return false;
                _save=new(); Identity=board; _serial = port; _cancel = new CancellationTokenSource(); token = _cancel.Token;
                Array.Clear(_loaded); _lastReceive = Environment.TickCount64;
            }
            SerialPort sessionPort = port;
            ConnectionChanged?.Invoke(true);
            RequestConfig(); StartTelemetry();
            RequestDeviceInfo(); RequestBrakeSource();
            _ = Task.Run(() => ReadLoop(sessionPort, token));
            _ = Task.Run(async () =>
            {
                int tick = 0;
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(200, token);
                        if (Environment.TickCount64 - Interlocked.Read(ref _lastReceive) > 2000) break;
                        tick++;
                        if (!AllConfigsLoaded && tick % 2 == 0) RequestConfig();
                        lock(_gate)
                        {
                            if(!ReferenceEquals(sessionPort,_serial)) break;
                            long now=Environment.TickCount64;
                            if(_save.TimedOut(now))
                            {
                                _save=new();
                                Array.Clear(_loaded);
                                RequestConfig();
                                Log("Conferma mancante. Verifica le tarature e premi Salva in EEPROM.");
                            }
                            else if(AllConfigsLoaded && _save.Begin(now)) SendPacket(0x03,Array.Empty<byte>());
                        }
                        Ping();
                        if (tick % 5 == 0) RequestDeviceInfo();
                    }
                }
                catch (OperationCanceledException) { }
                finally { DisconnectSession(sessionPort); }
            });
            port = null;
            return true;
        }
        catch (Exception ex) { Log(L.F($"Connessione: {ex.Message}")); return false; }
        finally { port?.Dispose(); Volatile.Write(ref _connecting, 0); }
    }
    private void ReadLoop(SerialPort port, CancellationToken token)
    {
        var parser = new PacketCodec();
        try
        {
            while (!token.IsCancellationRequested)
            {
                try { parser.Feed((byte)port.ReadByte(), (cmd, data) =>
                {
                    lock (_gate) { if (token.IsCancellationRequested || !ReferenceEquals(port, _serial)) return; ProcessIncomingPacket(cmd, data); }
                }); }
                catch (TimeoutException) { parser.Reset(); }
            }
        }
        catch (Exception ex) { if (!token.IsCancellationRequested) Log(L.F($"Lettura: {ex.Message}")); }
        finally { DisconnectSession(port); }
    }
    public async Task EnterFirmwareMode()
    {
        lock (_gate) { Disconnect(); _maintenance = true; }
        var timer = Stopwatch.StartNew();
        while (Volatile.Read(ref _connecting) != 0)
        {
            if (timer.ElapsedMilliseconds > 3000) throw new IOException(L.T("Connessione seriale ancora in uso: riprovare."));
            await Task.Delay(50);
        }
    }
    public void ExitFirmwareMode() { lock (_gate) _maintenance = false; }
    public void Disconnect()
    {
        lock (_gate)
        {
            if (_serial is not { } port) return;
            // Serial ordering puts this after the last edit even on an immediate exit.
            if (AllConfigsLoaded && _save.FlushOnClose) SendPacket(0x03,Array.Empty<byte>());
            DisconnectSession(port);
        }
    }
    private void DisconnectSession(SerialPort port)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(port, _serial)) return;
            _cancel?.Cancel();
            try { byte[] stop = PacketCodec.Encode(0x0A, Array.Empty<byte>()); port.Write(stop, 0, stop.Length); port.DtrEnable = false; } catch { }
            _serial = null; Identity=null; Array.Clear(_loaded);
            try { port.Dispose(); } catch { }
            _cancel?.Dispose(); _cancel = null;
        }
        ConnectionChanged?.Invoke(false);
    }
    public void SendPacket(byte cmd, byte[] payload)
    {
        Exception? failure = null;
        SerialPort? failedPort = null;
        lock (_gate)
        {
            if (_maintenance || _serial?.IsOpen != true) return;
            try { byte[] packet = PacketCodec.Encode(cmd, payload); _serial.Write(packet, 0, packet.Length); }
            catch (Exception ex) { failure = ex; failedPort = _serial; }
        }
        if (failure != null) { Log(L.F($"Invio: {failure.Message}")); if (failedPort != null) DisconnectSession(failedPort); }
    }
    public void RequestConfig()
    {
        for (byte i = 0; i < 3; i++) { lock (_gate) { if (_loaded[i]) continue; } SendPacket(0x01, new[] { i }); }
    }
    public void SendPedalCalibration(byte index, PedalCalibration calibration)
    {
        calibration.Validate(index);
        lock(_gate)
        {
            if(!AllConfigsLoaded)return;
            _save.Sent(Environment.TickCount64);
            SendPacket(0x02, new[] { index }.Concat(calibration.ToBytes()).ToArray());
        }
    }
    public bool SaveConfigToEeprom()
    {
        lock(_gate)
        {
            if(!AllConfigsLoaded || !_save.Begin(Environment.TickCount64,true))return false;
            SendPacket(0x03, Array.Empty<byte>());
            return IsConnected;
        }
    }
    public void ResetDefaults() { lock (_gate) { _save=new(); Array.Clear(_loaded); } SendPacket(0x05, Array.Empty<byte>()); }
    public bool HapticConnected => BoardProfile.Current.Gray ? IsConnected : Nano.IsConnected;
    public void TriggerHaptic(byte intensity, ushort duration) {
        duration=Math.Min(duration,(ushort)2000);
        if(BoardProfile.Current.Gray) SendPacket(0x06,new[]{intensity,(byte)duration,(byte)(duration>>8)});
        else Nano.Trigger(intensity,duration);
    }
    public void RequestBrakeSource() => SendPacket(0x0C, Array.Empty<byte>());
    public void SetBrakeSource(byte source) { if (source > 1) throw new ArgumentException("Sorgente freno non valida"); SendPacket(0x0C, new[] { source }); }
    public void Ping() => SendPacket(0x08, Array.Empty<byte>());
    public void RequestDeviceInfo() => SendPacket(0x0B, Array.Empty<byte>());
    public void StartTelemetry() => SendPacket(0x09, Array.Empty<byte>());
    private void ProcessIncomingPacket(byte cmd, byte[] data)
    {
        Interlocked.Exchange(ref _lastReceive, Environment.TickCount64);
        try
        {
            if (cmd == 0x01 && data.Length == 46 && data[0] < 3)
            {
                byte index = data[0]; var calibration = PedalCalibration.FromBytes(data, 1); calibration.Validate(index);
                lock (_gate) _loaded[index] = true;
                PedalCalibrationReceived?.Invoke(index, calibration);
            }
            else if (cmd == 0x04 && data.Length is 18 or 19) TelemetryReceived?.Invoke(TelemetryReport.FromBytes(data));
            else if (cmd == 0x0C && data.Length == 1 && data[0] <= 1) { Array.Clear(_loaded); BrakeSourceReceived?.Invoke(data[0]); RequestConfig(); }
            else if (cmd == 0x0B && data.Length == 8) DeviceInfoReceived?.Invoke(DeviceInfo.Parse(data));
            else if (cmd is 0x02 or 0x03 or 0x05 or 0x06 && data.Length == 1)
            {
                if(cmd==0x02)_save.Accepted(data[0]==1);
                if(cmd==0x03)_save.Completed(data[0]==1,Environment.TickCount64);
                if (data[0] != 1) {
                    Log(L.F($"Comando 0x{cmd:X2} rifiutato dal firmware."));
                    if(cmd is 0x02 or 0x05){Array.Clear(_loaded);RequestConfig();}
                    return;
                }
                AckReceived?.Invoke(cmd);
                if (cmd == 0x05) RequestConfig();
            }
        }
        catch (Exception ex) { Log(L.F($"Pacchetto ignorato: {ex.Message}")); }
    }
    public void Dispose() { lock (_gate) _disposed = true; Nano.Dispose(); Disconnect(); }
}

