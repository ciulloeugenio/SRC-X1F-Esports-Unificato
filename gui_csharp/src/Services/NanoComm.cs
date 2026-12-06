using System.IO.Ports;
using System.IO;
using System.Diagnostics;

namespace PedalCalibrator3Axis.Services;

// Independent UART session: never forwards motor commands to the Leonardo.
public interface INanoConnection
{
    bool IsConnected {get;}
    string? PortName {get;}
    bool Connect(string port);
    void Disconnect();
}
public sealed class NanoComm : INanoConnection, IDisposable
{
    private readonly object _gate = new();
    private SerialPort? _port;
    private CancellationTokenSource? _cancel;
    private int _connecting;
    private int _generation;
    private bool _disposed, _maintenance;
    public bool IsConnected { get { lock (_gate) return _port?.IsOpen == true; } }
    public string? PortName { get { lock (_gate) return _port?.PortName; } }
    public event Action<string>? StatusChanged;
    public event Action<ControllerIdentity?,string?>? IdentityChanged;
    public bool Connect(string name)
    {
        if (Interlocked.Exchange(ref _connecting, 1) != 0) return false;
        SerialPort? port = null;
        int generation;
        try
        {
            Disconnect();
            lock (_gate) { if (_disposed || _maintenance) return false; generation=_generation; }
            port = new SerialPort(name, 115200) { ReadTimeout=100, WriteTimeout=150, DtrEnable=true, NewLine="\n" };
            port.Open();
            // Opening FT232 DTR can reset the Nano; wait for slow old bootloaders too.
            var identity=NanoHandshake.Wait(port.ReadLine,()=>port.WriteLine("SRC_BOARD?"),()=> {
                lock(_gate)return _disposed || _maintenance || generation!=_generation;
            });
            if(identity?.Identification==null) throw new IOException($"Nessuna identità controller motore compatibile su {name}. Verifica la COM e carica il firmware V2/V3-1.0 appropriato.");
            CancellationToken token;
            lock(_gate)
            {
                if(_disposed || _maintenance || generation!=_generation) return false;
                _port=port;_cancel=new();token=_cancel.Token;
            }
            var session=port;port=null;
            IdentityChanged?.Invoke(identity.Identification,name);
            StatusChanged?.Invoke(identity.Identification.Summary(name)+" · D9 · PWM 20 kHz");
            _=Task.Run(async () =>
            {
                try
                {
                    while(!token.IsCancellationRequested)
                    {
                        await Task.Delay(500,token);
                        lock(_gate) { if(!ReferenceEquals(_port,session))return;session.WriteLine("SRC_BOARD?"); }
                        bool alive=false;var wait=Stopwatch.StartNew();
                        while(wait.ElapsedMilliseconds<500 && !token.IsCancellationRequested)
                        {
                            try {
                                var line=session.ReadLine().Trim();
                                if(line=="SRC_NANO:FAULT")throw new IOException("Watchdog Nano intervenuto: scollega e ricollega il Nano.");
                                if(NanoIdentity.Parse(line)!=null) {alive=true;break;}
                            }
                            catch(TimeoutException) { }
                        }
                        if(!alive)throw new IOException("Nano non risponde");
                    }
                }
                catch(OperationCanceledException) { }
                catch(Exception ex) { if(!token.IsCancellationRequested)StatusChanged?.Invoke("Nano: "+ex.Message); }
                finally { lock(_gate) if(ReferenceEquals(_port,session))Disconnect(); }
            });
            return true;
        }
        catch(UnauthorizedAccessException) {StatusChanged?.Invoke($"Porta {name} occupata o non accessibile: chiudi il monitor seriale Arduino IDE e gli altri programmi che usano questa COM.");return false;}
        catch(Exception ex) { StatusChanged?.Invoke(ex.Message);return false; }
        finally {port?.Dispose();Volatile.Write(ref _connecting,0);}
    }
    public void Trigger(byte power,ushort duration)
    {
        lock(_gate)
        {
            if(_maintenance || _port?.IsOpen!=true)return;
            try {_port.WriteLine($"MOTOR:{power},{Math.Min(duration,(ushort)2000)}");}
            catch(Exception ex) {StatusChanged?.Invoke("Nano: "+ex.Message);Disconnect();}
        }
    }
    public void Disconnect()
    {
        lock(_gate)
        {
            _generation++;
            _cancel?.Cancel();
            try { if(_port?.IsOpen==true)_port.WriteLine("MOTOR:0,0"); }catch { }
            _port?.Dispose();_port=null;IdentityChanged?.Invoke(null,null);_cancel?.Dispose();_cancel=null;
        }
    }
    public void Dispose() {lock(_gate)_disposed=true;Disconnect();}
    public async Task EnterFirmwareMode()
    {
        lock(_gate)_maintenance=true;Disconnect();var timer=Stopwatch.StartNew();
        while(Volatile.Read(ref _connecting)!=0)
        {
            if(timer.ElapsedMilliseconds>NanoHandshake.TimeoutMs+1000)throw new IOException("Attendo il rilascio della porta Nano; riprova.");
            await Task.Delay(50);
        }
    }
    public void ExitFirmwareMode(){lock(_gate)_maintenance=false;}
}
