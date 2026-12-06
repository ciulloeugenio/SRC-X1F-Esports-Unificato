using System.Text;
using System.Text.RegularExpressions;
namespace PedalCalibrator3Axis.Services;

public sealed record ControllerIdentity(int Family,string Role,Version Firmware,int MotorPin,int PwmHz)
{
    public BoardProfile Profile => BoardProfile.All[Family-1];
    public string VersionText => Firmware.Build>0 ? Firmware.ToString(3) : Firmware.ToString(2);
    public string Label => $"V{Family}-{VersionText}";
    public string Summary(string? port) => $"{Label} · {(Role=="HID"?"Pedali HID":"Vibrazione")} · {port??"porta non disponibile"}";
    public static ControllerIdentity? Parse(byte[] data) => Parse(Encoding.ASCII.GetString(data));
    public static ControllerIdentity? Parse(string text)
    {
        var m=Regex.Match(text.Trim(),@"\ASRC_BOARD:V([123])-(\d{1,3})\.(\d{1,3})(?:\.(\d{1,3}))?,(HID|MOTOR),D(\d{1,2}),(\d{1,5})\z");
        if(!m.Success)return null;
        int family=int.Parse(m.Groups[1].Value),major=int.Parse(m.Groups[2].Value),minor=int.Parse(m.Groups[3].Value);
        int patch=m.Groups[4].Success?int.Parse(m.Groups[4].Value):0,pin=int.Parse(m.Groups[6].Value),pwm=int.Parse(m.Groups[7].Value);
        string role=m.Groups[5].Value;
        if(major<1 || (role=="HID" ? pin!=(family==1?10:0)||pwm!=0 : family==1||pin!=9||pwm!=20000))return null;
        return new(family,role,new Version(major,minor,patch),pin,pwm);
    }
}
