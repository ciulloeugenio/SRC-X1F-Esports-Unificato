using System.IO;
namespace PedalCalibrator3Axis.Services;
public sealed record BoardProfile(string Id,string Name,bool Gray,bool DualLeonardo,string HidImage,string MotorImage)
{
    public static readonly BoardProfile[] All = {
        new("gray","V1-1.0 · Grigia",true,false,"GrayD10.hex",""),
        new("nano","V2-1.0 · Nano + Leonardo",false,false,"LeonardoNano.hex","Nano.hex"),
        new("dual","V3-1.0 · Leonardo + Leonardo",false,true,"LeonardoDual.hex","MotorLeonardo.hex") };
    public static BoardProfile Current {get;private set;}=All[1];
    public int Family => Gray?1:DualLeonardo?3:2;
    public string ReleaseLabel => $"V{Family}-1.0";
    public int MotorPin => Gray?10:9;
    public bool MatchesHardwareInfo(byte[] data) => data.Length==3 && data[0]==4 && data[1]==(Gray?1:2) && (!Gray || data[2]==MotorPin);
    public string SelectedHidImage => HidImage;
    private static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SRC-X1F-Unified");
    public static void Select(BoardProfile profile,bool save=true) {Current=profile;if(save){Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,"board.txt"),profile.Id);}}
    public static void Load(){try{Select(All.FirstOrDefault(p=>p.Id==File.ReadAllText(Path.Combine(Folder,"board.txt")))??All[1],false);}catch(IOException){}catch(UnauthorizedAccessException){}}
    public override string ToString()=>Name;
}
