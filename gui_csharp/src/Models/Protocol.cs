using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PedalCalibrator3Axis.Models
{
    public enum CurveMode : byte
    {
        Linear = 0,
        Gamma = 1,
        SCurve = 2,
        InvSCurve = 3,
        CustomLut = 4
    }

    public class PedalCalibration
    {
        public int RawMin { get; set; } = 0;
        public int RawMax { get; set; } = 32767;
        public ushort DeadzoneMin { get; set; } = 500;
        public ushort DeadzoneMax { get; set; } = 500;
        public byte Mode { get; set; } = (byte)CurveMode.Linear;
        public float Gamma { get; set; } = 1.0f;
        public ushort[] Lut { get; set; } = new ushort[11];
        public bool Invert { get; set; } = false;
        public bool EmaEnabled { get; set; } = true;
        public float EmaAlpha { get; set; } = 0.35f;

        public PedalCalibration()
        {
            ResetLut();
        }

        public void ResetLut()
        {
            Lut = new ushort[11];
            for (int i = 0; i <= 10; i++)
            {
                Lut[i] = (ushort)((i * 32767) / 10);
            }
        }

        public static PedalCalibration Defaults(byte index) => new PedalCalibration
        {
            RawMin = 0,
            RawMax = 32767,
            DeadzoneMin = (ushort)(index == 1 ? 300 : 200),
            DeadzoneMax = (ushort)(index == 1 ? 300 : 200),
            EmaAlpha = index == 1 ? 0.40f : 0.35f
        };

        public void Validate(byte index)
        {
            int limit = index == 1 ? 8388607 : 32767;
            int lower = index == 1 ? -8388608 : 0;
            if (index > 2 || RawMin < lower || RawMax < lower || RawMin > limit || RawMax > limit || RawMin == RawMax)
                throw new ArgumentException(L.T("Min/Max non validi per questo pedale."));
            if (DeadzoneMin > 6553 || DeadzoneMax > 6553 || Mode > 4 || !float.IsFinite(Gamma) || Gamma < 0.1f || Gamma > 5f ||
                !float.IsFinite(EmaAlpha) || EmaAlpha < 0.01f || EmaAlpha > 1f || Lut == null || Lut.Length != 11 || Array.Exists(Lut, x => x > 32767))
                throw new ArgumentException(L.T("Curva, zone morte o filtro non validi."));
        }

        public byte[] ToBytes()
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write(RawMin);
            bw.Write(RawMax);
            bw.Write(DeadzoneMin);
            bw.Write(DeadzoneMax);
            bw.Write(Mode);
            bw.Write(Gamma);
            for (int i = 0; i < 11; i++)
            {
                bw.Write(Lut != null && i < Lut.Length ? Lut[i] : (ushort)((i * 32767) / 10));
            }
            bw.Write((byte)(Invert ? 1 : 0));
            bw.Write((byte)(EmaEnabled ? 1 : 0));
            bw.Write(EmaAlpha);
            return ms.ToArray();
        }

        public static PedalCalibration FromBytes(byte[] data, int offset = 0)
        {
            using var ms = new MemoryStream(data, offset, 45);
            using var br = new BinaryReader(ms);
            var p = new PedalCalibration
            {
                RawMin = br.ReadInt32(),
                RawMax = br.ReadInt32(),
                DeadzoneMin = br.ReadUInt16(),
                DeadzoneMax = br.ReadUInt16(),
                Mode = br.ReadByte(),
                Gamma = br.ReadSingle(),
                Lut = new ushort[11]
            };
            for (int i = 0; i < 11; i++)
            {
                p.Lut[i] = br.ReadUInt16();
            }
            p.Invert = br.ReadByte() != 0;
            p.EmaEnabled = br.ReadByte() != 0;
            p.EmaAlpha = br.ReadSingle();
            return p;
        }

        public PedalCalibration Clone()
        {
            var copy = (PedalCalibration)this.MemberwiseClone();
            copy.Lut = (ushort[])this.Lut.Clone();
            return copy;
        }
    }

    public class TelemetryReport
    {
        public int RawGas { get; set; }
        public int RawBrake { get; set; }
        public int RawClutch { get; set; }

        public ushort Gas { get; set; }
        public ushort Brake { get; set; }
        public ushort Clutch { get; set; }

        public bool HasSensorStatus { get; set; }
        public bool BrakeHealthy { get; set; }

        public double GasPct => Math.Clamp(Gas / 327.67, 0.0, 100.0);
        public double BrakePct => Math.Clamp(Brake / 327.67, 0.0, 100.0);
        public double ClutchPct => Math.Clamp(Clutch / 327.67, 0.0, 100.0);

        public static TelemetryReport FromBytes(byte[] data)
        {
            if (data.Length < 18) return new TelemetryReport();
            using var ms = new MemoryStream(data);
            using var br = new BinaryReader(ms);
            return new TelemetryReport
            {
                RawGas = br.ReadInt32(),
                RawBrake = br.ReadInt32(),
                RawClutch = br.ReadInt32(),
                Gas = br.ReadUInt16(),
                Brake = br.ReadUInt16(),
                Clutch = br.ReadUInt16(),
                HasSensorStatus = data.Length >= 19,
                BrakeHealthy = data.Length >= 19 && (data[18] & 1) != 0
            };
        }
    }

    public class PedalProfile
    {
        public byte BrakeSource {get;set;}
        public HapticSettings Haptics { get; set; } = new();
        public string Name { get; set; } = "Default Profile";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public PedalCalibration Gas { get; set; } = new PedalCalibration();
        public PedalCalibration Brake { get; set; } = new PedalCalibration();
        public PedalCalibration Clutch { get; set; } = new PedalCalibration();

        public string ToJson()
        {
            if(BrakeSource>1)throw new ArgumentException("Sorgente freno non valida.");
            Gas.Validate(0); Brake.Validate(1); Clutch.Validate(2); Haptics.Validate();
            return JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        }

        public static PedalProfile? FromJson(string json)
        {
            var profile = JsonSerializer.Deserialize<PedalProfile>(json) ?? throw new ArgumentException(L.T("Profilo vuoto."));
            if(profile.BrakeSource>1)throw new ArgumentException("Sorgente freno non valida.");
            if (profile.Gas == null || profile.Brake == null || profile.Clutch == null) throw new ArgumentException(L.T("Profilo incompleto."));
            profile.Haptics ??= new HapticSettings();
            profile.Haptics.Validate();
            profile.Gas.Validate(0); profile.Brake.Validate(1); profile.Clutch.Validate(2);
            return profile;
        }
    }
}
