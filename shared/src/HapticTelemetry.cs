using System;
using System.Text;

namespace PedalHaptics;

public sealed class HapticTelemetry
{
    public string Game { get; set; } = "";
    public string Source { get; set; } = "";
    public bool Running { get; set; }
    public bool AbsSupported { get; set; }
    public bool AbsActive { get; set; }
    public bool LockSupported { get; set; }
    public bool LockEstimated { get; set; }
    public double SpeedKmh { get; set; }
    public double Brake { get; set; }
    public double LockLevel { get; set; }
    public long ReceivedAt { get; set; }
}

public static class BridgePacket
{
    public const int Port = 28977;
    public const int Size = 88;
    public static byte[] Encode(HapticTelemetry value)
    {
        byte[] data = new byte[Size];
        data[0] = 80; data[1] = 68; data[2] = 72; data[3] = 50; data[4] = 1;
        data[5] = (byte)((value.Running ? 1 : 0) | (value.AbsSupported ? 2 : 0) | (value.AbsActive ? 4 : 0) |
            (value.LockSupported ? 8 : 0) | (value.LockEstimated ? 16 : 0));
        Array.Copy(BitConverter.GetBytes((float)value.SpeedKmh), 0, data, 8, 4);
        Array.Copy(BitConverter.GetBytes((float)value.Brake), 0, data, 12, 4);
        Array.Copy(BitConverter.GetBytes((float)value.LockLevel), 0, data, 16, 4);
        byte[] name = Encoding.UTF8.GetBytes(value.Game);
        Array.Copy(name, 0, data, 24, Math.Min(63, name.Length));
        return data;
    }
    public static HapticTelemetry Decode(byte[] data)
    {
        if (data.Length != Size || data[0] != 80 || data[1] != 68 || data[2] != 72 || data[3] != 50 || data[4] != 1 || (data[5] & 224) != 0)
            throw new ArgumentException("Pacchetto SimHub non valido.");
        double speed = BitConverter.ToSingle(data, 8), brake = BitConverter.ToSingle(data, 12), wheelLock = BitConverter.ToSingle(data, 16);
        if (double.IsNaN(speed) || double.IsInfinity(speed) || speed < 0 || speed > 1500 ||
            double.IsNaN(brake) || brake < 0 || brake > 1 || double.IsNaN(wheelLock) || wheelLock < 0 || wheelLock > 1)
            throw new ArgumentException("Valori SimHub non validi.");
        int end = Array.IndexOf(data, (byte)0, 24, 64);
        return new HapticTelemetry {
            Game = Encoding.UTF8.GetString(data, 24, (end < 0 ? Size : end) - 24), Source = "SimHub",
            Running = (data[5] & 1) != 0, AbsSupported = (data[5] & 2) != 0, AbsActive = (data[5] & 4) != 0,
            LockSupported = (data[5] & 8) != 0, LockEstimated = (data[5] & 16) != 0,
            SpeedKmh = speed, Brake = brake, LockLevel = wheelLock
        };
    }
}

public static class WheelLockEstimator
{
    // Circumferential wheel speeds and vehicle speed must both be in metres/second.
    public static double FromWheelSpeeds(double vehicleSpeed, double[] wheelSpeeds)
    {
        if (vehicleSpeed < 3 || double.IsNaN(vehicleSpeed) || double.IsInfinity(vehicleSpeed) || wheelSpeeds.Length != 4) return 0;
        double result = 0;
        foreach (double speed in wheelSpeeds)
        {
            if (double.IsNaN(speed) || double.IsInfinity(speed)) return 0;
            result = Math.Max(result, 1 - Math.Abs(speed) / vehicleSpeed);
        }
        return Math.Max(0, Math.Min(1, result));
    }
}
