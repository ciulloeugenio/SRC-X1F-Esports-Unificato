using System.IO;
using System.Text.Json;

namespace PedalCalibrator3Axis.Services;

public sealed record RememberedNano(string Port,string PnpId,string Location,string Vid,string Pid);
public sealed class NanoDevicePreferences
{
    public bool Enabled {get;set;}=true;
    public RememberedNano? Device {get;set;}
}
public sealed class NanoDeviceStore
{
    readonly string? _customPath;
    string _path => _customPath??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SRC-X1F-Unified",BoardProfile.Current.Id,"motor-device.json");
    public NanoDeviceStore(string? path=null)=>_customPath=path;
    public NanoDevicePreferences Load()
    {
        try{return JsonSerializer.Deserialize<NanoDevicePreferences>(File.ReadAllText(_path))??new();}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){return new();}
    }
    public void Save(NanoDevicePreferences state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        File.WriteAllText(_path+".tmp",JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(_path+".tmp",_path,true);
    }
}
// Owns discovery policy only; NanoComm still verifies the firmware before publishing a session.
public sealed class NanoAutoConnect : IDisposable
{
    readonly INanoConnection _nano;
    readonly NanoDeviceStore _store;
    readonly Func<IReadOnlyList<FirmwareDevice>> _list;
    readonly Func<long> _now;
    readonly object _gate=new();
    NanoDevicePreferences _state;
    bool _maintenance,_manual,_disposed;
    int _attempting,_generation;
    long _next;
    string? _preferredPort;
    public event Action<string>? StatusChanged;
    public bool Enabled {get{lock(_gate)return _state.Enabled;}}
    public RememberedNano? Remembered {get{lock(_gate)return _state.Device;}}
    public NanoAutoConnect(INanoConnection nano,NanoDeviceStore store,Func<IReadOnlyList<FirmwareDevice>>? list=null,Func<long>? now=null)
    {_nano=nano;_store=store;_list=list??FirmwareDevices.Scan;_now=now??(()=>Environment.TickCount64);_state=store.Load();}
    void Save(){try{_store.Save(_state);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){StatusChanged?.Invoke("Nano connesso, ma impossibile salvare la preferenza: "+ex.Message);}}
    public void ReloadForBoard(){lock(_gate){_state=_store.Load();_preferredPort=null;_next=0;_manual=false;}}
    public static IReadOnlyList<FirmwareDevice> Candidates(IEnumerable<FirmwareDevice> inventory,RememberedNano? known,string? leonardo)
    {
        var board=BoardProfile.Current;
        if(board.Gray)return Array.Empty<FirmwareDevice>();
        bool SavedPort(FirmwareDevice d)=>d.Port.Equals(known?.Port,StringComparison.OrdinalIgnoreCase);
        var candidates=inventory.Where(d=>!d.Port.Equals(leonardo,StringComparison.OrdinalIgnoreCase))
            .Where(d=>d.MotorCandidate(board.DualLeonardo) || (SavedPort(d) && d.PnpId==""))
            .Where(d=>!board.DualLeonardo || d.DedicatedMotor || !string.IsNullOrEmpty(leonardo))
            .OrderByDescending(d=>d.DedicatedMotor).ToArray();
        if(known!=null)
        {
            var match=candidates.Where(d=>!string.IsNullOrEmpty(known.PnpId) &&
                d.PnpId.Equals(known.PnpId,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(match.Length>0)return match;
            var fallback=candidates.Where(d=>SavedPort(d) && (d.PnpId=="" || string.IsNullOrEmpty(known.PnpId)
                || (board.DualLeonardo && (d.SharedPid || d.DedicatedMotor)))).ToArray();
            if(fallback.Length>0)return fallback;
            if(!board.DualLeonardo)return Array.Empty<FirmwareDevice>();
            var motors=candidates.Where(d=>d.DedicatedMotor || d.SharedPid).ToArray();
            return motors.Length==1 ? motors : Array.Empty<FirmwareDevice>();
        }
        return candidates.Where(d=>board.DualLeonardo || d.Vid is "0403" or "1A86" or "10C4").ToArray();
    }
    bool Cancelled(int generation){lock(_gate)return _disposed||_maintenance||_manual||!_state.Enabled||generation!=_generation;}
    void Remember(string port,IReadOnlyList<FirmwareDevice> inventory)
    {
        var device=inventory.FirstOrDefault(d=>string.Equals(d.Port,port,StringComparison.OrdinalIgnoreCase));
        lock(_gate){
            if(string.IsNullOrEmpty(device?.PnpId) && _state.Device?.Port==port){Save();return;}
            _state.Device=new(port,device?.PnpId??"",device?.Location??"",device?.Vid??"",device?.Pid??"");Save();}
    }
    public async Task TryConnectAsync(string? leonardo)
    {
        int generation;RememberedNano? known;string? preferred;
        lock(_gate){if(_disposed||_maintenance||_manual||!_state.Enabled||_nano.IsConnected||_now()<_next)return;generation=_generation;known=_state.Device;preferred=_preferredPort;}
        if(Interlocked.Exchange(ref _attempting,1)!=0)return;
        bool probed=false;
        try
        {
            var inventory=await Task.Run(_list);
            var candidates=preferred==null?Candidates(inventory,known,leonardo):Candidates(inventory,null,leonardo).Where(d=>d.Port==preferred).ToArray();
            // A 32U4 runtime port may be renumbered after flashing a new USB PID.
            if(preferred!=null && candidates.Count==0 && BoardProfile.Current.DualLeonardo)candidates=Candidates(inventory,known,leonardo);
            foreach(var device in candidates)
            {
                if(Cancelled(generation))return;
                StatusChanged?.Invoke("Connessione automatica controller motore su "+device.Port+": attendo l'identificazione...");
                probed=true;
                bool connected=await Task.Run(()=>_nano.Connect(device.Port));
                if(Cancelled(generation)){if(connected)_nano.Disconnect();return;}
                if(connected){Remember(device.Port,inventory);lock(_gate)_preferredPort=null;return;}
            }
        }
        catch(Exception ex){StatusChanged?.Invoke("Ricerca controller motore: "+ex.Message);}
        finally{lock(_gate)_next=_now()+(probed?5000:0);Volatile.Write(ref _attempting,0);}
    }
    async Task WaitIdle()
    {
        long start=Environment.TickCount64;
        while(Volatile.Read(ref _attempting)!=0){if(Environment.TickCount64-start>12000)throw new IOException("Attendo il rilascio della ricerca Nano.");await Task.Delay(25);}
    }
    public async Task<bool> ConnectManualAsync(string port)
    {
        int generation;
        lock(_gate){if(_disposed||_manual)return false;_maintenance=false;_manual=true;generation=++_generation;}
        _nano.Disconnect();
        try
        {
            await WaitIdle();
            bool ok=await Task.Run(()=>_nano.Connect(port));
            lock(_gate)if(_disposed||_maintenance||generation!=_generation){_nano.Disconnect();return false;}
            if(ok){
                IReadOnlyList<FirmwareDevice> inventory;
                try{inventory=await Task.Run(_list);}catch(Exception ex){inventory=Array.Empty<FirmwareDevice>();StatusChanged?.Invoke("Nano riconosciuto; metadati della porta non disponibili: "+ex.Message);}
                lock(_gate){if(_disposed||_maintenance||generation!=_generation){_nano.Disconnect();return false;}_state.Enabled=true;_preferredPort=null;Remember(port,inventory);}
            }
            return ok;
        }
        finally{lock(_gate){_manual=false;_next=_now()+5000;}}
    }
    public void SetEnabled(bool enabled)
    {
        lock(_gate){_state.Enabled=enabled;_generation++;_next=0;if(enabled)_maintenance=false;Save();}
        if(!enabled)_nano.Disconnect();
    }
    public void DisconnectManually(){SetEnabled(false);StatusChanged?.Invoke("Nano disconnesso: connessione automatica disattivata. Riattivala o premi Connetti Nano.");}
    public async Task SuspendAsync()
    {
        lock(_gate){_maintenance=true;_generation++;}_nano.Disconnect();await WaitIdle();
    }
    public void Resume(bool uploadSucceeded)
    {
        lock(_gate){_maintenance=!uploadSucceeded;_next=0;}
        if(!uploadSucceeded)StatusChanged?.Invoke("Nano: riconnessione sospesa dopo il caricamento non confermato. Premi Connetti Nano o riattiva l'automatismo per riprovare.");
    }
    public void PreferUploadedPort(string port){lock(_gate)_preferredPort=port;}
    public void Dispose(){lock(_gate){_disposed=true;_generation++;}_nano.Disconnect();}
}
