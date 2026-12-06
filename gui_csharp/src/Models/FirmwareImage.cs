using System.Security.Cryptography;
using System.Text;

namespace PedalCalibrator3Axis.Models;

public sealed record FirmwareImage(byte[] HexBytes, byte[] FlashBytes, int WrittenBytes, string Sha256, bool HasProductName)
{
    public const string ProductName = "SRC-X1F ESPORTS";
    public const int MaximumSize = 28672;
    public static FirmwareImage Parse(byte[] hex)
    {
        if (hex.Length > 256000) throw new ArgumentException(L.T("HEX troppo grande per Leonardo."));
        var flash = Enumerable.Repeat((byte)255, MaximumSize).ToArray();
        var seen = new bool[MaximumSize];
        uint basis = 0; bool eof = false; int written = 0;
        foreach (string raw in Encoding.ASCII.GetString(hex).Split('\n'))
        {
            string line = raw.Trim(); if (line.Length == 0) continue;
            if (eof || !line.StartsWith(':') || line.Length < 11 || line.Length % 2 == 0) throw new ArgumentException(L.T("Formato Intel HEX non valido."));
            byte[] record;
            try { record = Convert.FromHexString(line[1..]); } catch (FormatException) { throw new ArgumentException(L.T("Caratteri HEX non validi.")); }
            if (record.Length != record[0] + 5 || record.Sum(x => (int)x) % 256 != 0) throw new ArgumentException(L.T("Lunghezza o checksum HEX non valido."));
            uint address = (uint)(record[1] << 8 | record[2]);
            int count = record[0], type = record[3];
            if (type == 0)
            {
                if (basis + address + count > MaximumSize) throw new ArgumentException(L.T("HEX fuori dall'area applicazione: il bootloader non deve essere sovrascritto."));
                for (int i = 0; i < count; i++)
                {
                    int at = (int)(basis + address) + i;
                    if (seen[at]) throw new ArgumentException(L.T("Indirizzi HEX sovrapposti."));
                    seen[at] = true; flash[at] = record[4 + i]; written++;
                }
            }
            else if (type == 1 && count == 0 && address == 0) eof = true;
            else if (type is 2 or 4 && count == 2 && address == 0) basis = (uint)(record[4] << 8 | record[5]) << (type == 2 ? 4 : 16);
            else throw new ArgumentException(L.T("Tipo record HEX non supportato per il caricamento AVR."));
        }
        if (!eof || written == 0 || !seen[0] || !seen[1]) throw new ArgumentException(L.T("HEX incompleto: servono programma, vettore iniziale e fine file."));
        bool named = Encoding.ASCII.GetString(flash).Contains(ProductName, StringComparison.Ordinal);
        return new FirmwareImage(hex, flash, written, Convert.ToHexString(SHA256.HashData(hex)), named);
    }
}
