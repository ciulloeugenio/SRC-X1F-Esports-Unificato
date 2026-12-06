using System;
using System.Collections.Generic;

namespace PedalCalibrator3Axis.Models;

public sealed class PacketCodec
{
    private readonly List<byte> _bytes = new();
    public static byte[] Encode(byte command, byte[] payload)
    {
        if (payload.Length > 59) throw new ArgumentException(L.T("Pacchetto troppo lungo."));
        byte[] packet = new byte[payload.Length + 5];
        packet[0] = 0xAA; packet[1] = 0x55; packet[2] = command; packet[3] = (byte)payload.Length;
        byte checksum = (byte)(command ^ payload.Length);
        for (int i = 0; i < payload.Length; i++) { packet[i + 4] = payload[i]; checksum ^= payload[i]; }
        packet[^1] = checksum;
        return packet;
    }
    public void Reset() => _bytes.Clear();
    public void Feed(byte value, Action<byte, byte[]> receive)
    {
        _bytes.Add(value);
        while (_bytes.Count >= 2)
        {
            if (_bytes[0] != 0xAA || _bytes[1] != 0x55) { _bytes.RemoveAt(0); continue; }
            if (_bytes.Count < 4) return;
            int length = _bytes[3];
            if (length > 59) { _bytes.RemoveAt(0); continue; }
            if (_bytes.Count < length + 5) return;
            byte checksum = (byte)(_bytes[2] ^ length);
            for (int i = 0; i < length; i++) checksum ^= _bytes[i + 4];
            if (checksum != _bytes[length + 4]) { _bytes.RemoveAt(0); continue; }
            byte command = _bytes[2];
            byte[] payload = _bytes.GetRange(4, length).ToArray();
            _bytes.RemoveRange(0, length + 5);
            receive(command, payload);
        }
    }
}
