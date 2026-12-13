using System.IO;
using System.Collections.Concurrent;
using PedalCalibrator3Axis.Services;

internal static class AutoNanoTests
{
    sealed class FakeNano : INanoConnection
    {
        public bool IsConnected {get;private set;}
        public string? PortName {get;private set;}
        public ConcurrentQueue<string> Attempts=new();
        public Func<string,bool> Accept=port=>port=="COM5"||port=="COM9";
        public Action? Closed;
        public bool Connect(string port){Attempts.Enqueue(port);bool ok=Accept(port);IsConnected=ok;PortName=ok?port:null;return ok;}
        public void Disconnect(){IsConnected=false;PortName=null;Closed?.Invoke();}
    }
    public static async Task<int> Run()
    {
        int count=0;
        void Check(bool ok,string text){if(!ok)throw new Exception("Nano auto: "+text);count++;}
        var nano5=new FirmwareDevice("COM5","FT232",@"FTDIBUS\VID_0403+PID_6001+SERIAL_A\0000","usb1","0403","6001");
        var other=new FirmwareDevice("COM6","FT232",@"FTDIBUS\VID_0403+PID_6001+SERIAL_B\0000","usb2","0403","6001");
        var unknown=new FirmwareDevice("COM1","unknown","","","","");
        var leo=new FirmwareDevice("COM7","Leo",@"USB\VID_2371&PID_8067","usb3","2371","8067");
        var known=new RememberedNano("COM5",nano5.PnpId,nano5.Location,nano5.Vid,nano5.Pid);
        Check(NanoAutoConnect.Candidates(new[]{leo,unknown,nano5},null,"COM7").Single()==nano5,"initial discovery probes USB bridges only");
        Check(NanoAutoConnect.Candidates(new[]{unknown with {Port="COM5"}},known,"COM7").Count==1,"saved COM without WMI");
        BoardProfile.Select(BoardProfile.All[2],false);
        var dualMotor=new FirmwareDevice("COM12","MOTOR","new","usb4","2371","8068");
        Check(NanoAutoConnect.Candidates(new[]{leo,dualMotor},known,null).Single()==dualMotor,"unique motor after USB move");
        Check(NanoAutoConnect.Candidates(new[]{dualMotor,dualMotor with {Port="COM13"}},known,null).Count==0,"ambiguous replacement");
        var shared=leo with { Port="COM8", PnpId="usb-motor", Location="usb8" };
        var pair=new[]{leo,shared};
        Check(NanoAutoConnect.Candidates(pair,null,null).Count==0,"wait for HID with identical USB descriptors");
        Check(NanoAutoConnect.Candidates(pair,null,"COM7").Single()==shared,"legacy 8067 motor offered after HID");
        Check(NanoAutoConnect.Candidates(pair,null,"COM8").Single()==leo,"reversed role assignment");
        var saved=new RememberedNano("COM8","usb-motor","usb8","2371","8067");
        Check(NanoAutoConnect.Candidates(pair,saved,null).Count==0,"saved COM cannot preempt HID startup");
        var swapped=new[]{leo with {Port="COM8"},shared with {Port="COM7"}};
        Check(NanoAutoConnect.Candidates(swapped,saved,"COM8").Single().Port=="COM7","COM assignment swapped");
        var tempFile=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        var motorStore=new NanoDeviceStore(tempFile);
        var simulated=new FakeNano{Accept=port=>port=="COM8"};
        using(var session=new NanoAutoConnect(simulated,motorStore,()=>pair))
        {
            await session.TryConnectAsync(null);
            await session.TryConnectAsync("COM7");
            Check(simulated.Attempts.SequenceEqual(new[]{"COM8"}) && simulated.IsConnected,"first V3 discovery skips HID");
        }
        simulated.Accept=port=>port=="COM7";
        using(var session=new NanoAutoConnect(simulated,motorStore,()=>swapped))
        {
            await session.TryConnectAsync("COM8");
            Check(simulated.PortName=="COM7" && motorStore.Load().Device?.Port=="COM7","V3 restart updates persistent port");
        }
        File.Delete(tempFile);
        BoardProfile.Select(BoardProfile.All[1],false);
        var nano9=nano5 with{Port="COM9"};
        Check(NanoAutoConnect.Candidates(new[]{other,nano9},known,"COM7").Single()==nano9,"saved PnP follows COM renumbering");
        Check(NanoAutoConnect.Candidates(new[]{other},known,"COM7").Count==0,"different physical Nano not substituted");
        Check(NanoAutoConnect.Candidates(new[]{nano5},known,"COM5").Count==0,"connected Leonardo port excluded even with misleading metadata");
        string folder=Path.Combine(Path.GetTempPath(),"SRC-NanoAuto-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        var store=new NanoDeviceStore(Path.Combine(folder,"nano-device.json"));
        var fake=new FakeNano();long clock=0;IReadOnlyList<FirmwareDevice> inventory=new[]{other,nano5,leo};
        using(var auto=new NanoAutoConnect(fake,store,()=>inventory,()=>clock))
        {
            await auto.TryConnectAsync("COM7");
            Check(fake.IsConnected&&fake.Attempts.SequenceEqual(new[]{"COM6","COM5"}),"wrong firmware rejected, verified Nano accepted");
            Check(store.Load().Device?.PnpId==nano5.PnpId,"only successful identity stored persistently");
            int attempts=fake.Attempts.Count;await auto.TryConnectAsync("COM7");Check(fake.Attempts.Count==attempts,"connected Nano not reopened or reset");
            fake.Disconnect();await auto.TryConnectAsync("COM7");Check(fake.Attempts.Count==attempts,"retry backoff prevents immediate reopen loop");
            inventory=new[]{nano9,other,leo};clock+=6000;await auto.TryConnectAsync("COM7");
            Check(fake.PortName=="COM9"&&store.Load().Device?.Port=="COM9","unplug and changed COM reconnect corresponding Nano");
            auto.DisconnectManually();clock+=6000;await auto.TryConnectAsync("COM7");
            Check(!fake.IsConnected&&!store.Load().Enabled,"manual disconnect persists disabled auto mode");
            auto.SetEnabled(true);await auto.TryConnectAsync("COM7");Check(fake.IsConnected,"reenabling auto reconnects");
            await auto.SuspendAsync();clock+=6000;attempts=fake.Attempts.Count;await auto.TryConnectAsync("COM7");
            Check(!fake.IsConnected&&fake.Attempts.Count==attempts,"firmware maintenance prevents auto connection");
            auto.Resume(true);await auto.TryConnectAsync("COM7");Check(fake.IsConnected,"successful firmware upload resumes auto connection");
            await auto.SuspendAsync();auto.Resume(false);clock+=6000;await auto.TryConnectAsync("COM7");
            Check(!fake.IsConnected,"unconfirmed firmware upload leaves automatic attempts suspended");
            Check(await auto.ConnectManualAsync("COM5"),"explicit manual selection resumes and remembers desired Nano");
            Check(store.Load().Device?.Port=="COM5","manual verified device saved");
            await auto.SuspendAsync();auto.PreferUploadedPort("COM6");auto.Resume(true);
            fake.Accept=_=>true;await auto.TryConnectAsync("COM7");
            Check(fake.PortName=="COM6"&&store.Load().Device?.PnpId==other.PnpId,"just-flashed Nano verified and remembered before normal retries");
        }
        using(var reopened=new NanoAutoConnect(fake,store,()=>new[]{other},()=>clock))
        {await reopened.TryConnectAsync("COM7");Check(fake.PortName=="COM6","new application session restores saved physical Nano");}
        var entered=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var released=new ManualResetEventSlim(false);
        var busy=new FakeNano{Accept=port=>{entered.TrySetResult(true);released.Wait(3000);return true;},Closed=()=>released.Set()};
        var concurrentStore=new NanoDeviceStore(Path.Combine(folder,"concurrent.json"));
        using(var auto=new NanoAutoConnect(busy,concurrentStore,()=>new[]{nano5},()=>clock))
        {
            var first=auto.TryConnectAsync("COM7");await entered.Task;
            await auto.TryConnectAsync("COM7");Check(busy.Attempts.Count==1,"overlapping timer ticks start only one discovery");
            await auto.SuspendAsync();await first;
            Check(!busy.IsConnected&&concurrentStore.Load().Device==null,"cancelled connection cannot commit or remember during upload");
        }
        return count;
    }
}
