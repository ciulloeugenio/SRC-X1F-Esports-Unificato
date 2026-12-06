using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using PedalCalibrator3Axis.Models;
namespace PedalCalibrator3Axis.Services;
public static class DualFirmwareUploader
{
    public static async Task Upload(bool nano,string port,bool oldBootloader,IProgress<string> log)
    {
        var profile=BoardProfile.Current;
        if(nano && profile.Gray)throw new IOException("La scheda grigia usa un solo controller.");
        bool avrNano=nano&&!profile.DualLeonardo;
        byte[] hex=FirmwareTools.Resource(nano?profile.MotorImage:profile.SelectedHidImage);
        var image=FirmwareImage.Parse(hex);
        if(!nano && !image.HasProductName)throw new IOException("Identità firmware Leonardo non valida.");
        if(!Encoding.ASCII.GetString(image.FlashBytes).Contains($"SRC_BOARD:{profile.ReleaseLabel},{(nano?"MOTOR":"HID")},"))throw new IOException("Famiglia o ruolo dell’immagine firmware non corrispondente alla selezione.");
        var devices=await Task.Run(FirmwareDevices.List);
        var selected=devices.SingleOrDefault(x=>x.Port==port)??throw new IOException("La porta selezionata non è più presente.");
        if(avrNano && selected.IsSupported)throw new IOException("Questa porta appartiene a una scheda 32U4, non al Nano.");
        string bootPort=port;
        if(!avrNano)
        {
            if(!selected.IsSupported)throw new IOException("Seleziona il Leonardo o il suo bootloader.");
            if(!selected.IsBootloader)
            {
                if(string.IsNullOrEmpty(selected.Location))throw new IOException("Connessione USB fisica non identificata.");
                log.Report("Riavvio Leonardo; ricerca bootloader sulla stessa connessione USB...");
                try {using var reset=new System.IO.Ports.SerialPort(port,1200){DtrEnable=true};reset.Open();await Task.Delay(150);reset.DtrEnable=false;}
                catch(IOException) { }
                var timer=Stopwatch.StartNew();FirmwareDevice? boot=null;
                while(timer.ElapsedMilliseconds<10000)
                {
                    boot=FirmwareDevices.MatchBootloader(selected,await Task.Run(FirmwareDevices.List));
                    if(boot!=null)break;await Task.Delay(150);
                }
                bootPort=boot?.Port??throw new IOException("Bootloader Leonardo non trovato sulla stessa connessione USB.");
            }
        }
        string folder=Path.Combine(FirmwareTools.DirectoryPath,"uploads",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);string staged=Path.Combine(folder,nano?"Nano.hex":"Leonardo.hex");File.WriteAllBytes(staged,hex);
        string exe=FirmwareTools.Extract(FirmwareTools.DirectoryPath,"avrdude.exe");
        string conf=FirmwareTools.Extract(FirmwareTools.DirectoryPath,"avrdude.conf");
        foreach(string name in new[]{"LICENSE-avrdude.txt","avrdude-source.zip","avrdude-arduino-patches-source.zip","AVRDUDE-SOURCES.md"})FirmwareTools.Extract(FirmwareTools.DirectoryPath,name);
        var start=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(string arg in new[]{"-C",conf,"-p",avrNano?"atmega328p":"atmega32u4","-c",avrNano?"arduino":"avr109","-P",bootPort,"-b",avrNano&&!oldBootloader?"115200":"57600","-D","-U","flash:w:"+staged+":i"})start.ArgumentList.Add(arg);
        log.Report($"{(nano?"Nano":"Leonardo")} · {bootPort} · {image.WrittenBytes} byte · SHA256 {image.Sha256}");
        using var process=new Process{StartInfo=start};var output=new StringBuilder();
        void Line(object sender,DataReceivedEventArgs e){if(e.Data!=null){lock(output)output.AppendLine(e.Data);log.Report(e.Data);}}
        process.OutputDataReceived+=Line;process.ErrorDataReceived+=Line;
        if(!process.Start())throw new IOException("Impossibile avviare avrdude.");
        process.BeginOutputReadLine();process.BeginErrorReadLine();
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try{await process.WaitForExitAsync(timeout.Token);process.WaitForExit();}
        catch(OperationCanceledException){try{process.Kill(true);}catch{}throw new IOException("Tempo scaduto: scrittura non confermata.");}
        string result;lock(output)result=output.ToString();
        if(process.ExitCode!=0 || !Regex.IsMatch(result,@"(?im)^.*\bflash\b.*\bverified\b.*$"))throw new IOException("Scrittura/verifica flash non confermata. Consulta il registro.");
        log.Report("Flash scritto e verificato mediante rilettura.");
    }
}
