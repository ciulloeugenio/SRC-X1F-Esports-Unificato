namespace PedalCalibrator3Axis.Models;

// PinHigh is an instantaneous digital readback, not a motor-current sensor.
public sealed record DeviceInfo(byte Major, byte Minor, byte Patch, bool ActiveLow,
    byte Intensity, byte Pwm, bool PinHigh, bool IsOutput)
{
    public string Version => $"{Major}.{Minor}.{Patch}";
    public static DeviceInfo Parse(byte[] data)
    {
        if (data.Length != 8 || data[3] > 1 || data[6] > 1 || data[7] > 1)
            throw new ArgumentException("Invalid device diagnostics packet.");
        return new(data[0], data[1], data[2], data[3] != 0, data[4], data[5], data[6] != 0, data[7] != 0);
    }
    public string Summary => $"{Services.BoardProfile.Current.Name} · firmware {Version} · HID Rx/Ry/Rz 0–32767.";
    public string Diagnostic => Summary;
}
