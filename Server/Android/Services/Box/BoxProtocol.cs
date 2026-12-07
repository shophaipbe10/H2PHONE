namespace H2.Server.Android.Services.Box;

internal static class BoxProtocol
{
    public const int ChannelCount = 20;
    private const int ChannelStatusOffset = 5 + 2 + 4 + 4 + 6 + 12 + 20 + 1;
    private const int DefaultModeOffset = 5 + 2 + 4 + 4 + 6 + 12;

    public static byte[] Request(byte command, params byte[] data)
    {
        int bodyLength = data.Length + 1;
        byte[] frame = new byte[bodyLength + 7];
        frame[0] = 0xDC;
        frame[1] = 0xAC;
        // P30 requests encode body length in network byte order.
        frame[2] = (byte)(bodyLength >> 8);
        frame[3] = (byte)bodyLength;
        frame[4] = 1;
        frame[5] = command;
        data.CopyTo(frame, 6);
        ushort crc = Crc(frame.AsSpan(0, frame.Length - 2));
        frame[^2] = (byte)crc;
        frame[^1] = (byte)(crc >> 8);
        return frame;
    }

    public static ushort Crc(ReadOnlySpan<byte> bytes)
    {
        int crc = 0xFFFF;
        foreach (byte value in bytes)
        {
            for (int bit = 7; bit >= 0; bit--)
            {
                bool differs = ((crc >> 15) & 1) != ((value >> bit) & 1);
                crc = (crc << 1) & 0xFFFF;
                if (differs) crc ^= 0x1021;
            }
        }
        return (ushort)crc;
    }

    public static bool TryTakeFrame(List<byte> buffer, out byte[] frame)
    {
        frame = [];
        while (buffer.Count >= 2 && (buffer[0] != 0xDC || buffer[1] != 0xAC))
            buffer.RemoveAt(0);
        if (buffer.Count < 7) return false;
        int length = buffer[2] | buffer[3] << 8;
        if (length is < 1 or > 2048)
        {
            buffer.RemoveAt(0);
            return false;
        }
        if (buffer.Count < length + 7) return false;
        byte[] candidate = buffer.Take(length + 7).ToArray();
        buffer.RemoveRange(0, candidate.Length);
        ushort actual = (ushort)(candidate[^2] | candidate[^1] << 8);
        if (Crc(candidate.AsSpan(0, candidate.Length - 2)) != actual) return false;
        frame = candidate;
        return true;
    }

    public static int[] ReadModes(byte[] response)
    {
        ValidateChannelStatus(response);
        return response.Skip(ChannelStatusOffset).Take(ChannelCount).Select(value => value & 0x0F).ToArray();
    }

    public static bool[] ReadBoardPresence(byte[] response)
    {
        ValidateChannelStatus(response);
        return response.Skip(ChannelStatusOffset).Take(ChannelCount)
            .Select(value => (value >> 4) is 1 or 3).ToArray();
    }

    public static int ReadDefaultMode(byte[] response)
    {
        ValidateChannelStatus(response);
        return response[DefaultModeOffset + ChannelCount - 1];
    }

    public static int ReadFanSpeed(byte[] response)
    {
        ValidateChannelStatus(response);
        return response[ChannelStatusOffset - 1];
    }

    public static bool TryReadTelemetry(byte[] frame, out float temperature, out float voltage, out bool[] boardPresent)
    {
        temperature = 0;
        voltage = 0;
        boardPresent = [];
        // Hardware DeviceData: command, then 20 (presence byte + current float),
        // voltage float, fan byte, two floats, temperature float, final float.
        const int bodyStart = 5;
        const int voltageOffset = bodyStart + 1 + ChannelCount * 5;
        const int temperatureOffset = voltageOffset + 4 + 1 + 4;
        if (frame.Length < temperatureOffset + 4 + 4 + 2 || frame[4] != 0 || frame[5] != 8)
            return false;
        voltage = BitConverter.ToSingle(frame, voltageOffset);
        temperature = BitConverter.ToSingle(frame, temperatureOffset);
        if (!float.IsFinite(voltage) || !float.IsFinite(temperature)) return false;
        boardPresent = Enumerable.Range(0, ChannelCount)
            .Select(index => (frame[bodyStart + 1 + index * 5] >> 4) is 1 or 3)
            .ToArray();
        return true;
    }

    private static void ValidateChannelStatus(byte[] response)
    {
        // ReadSys: response(2), ID(4), version(4), MAC(6), IP/mask/gateway(12), defaults(20), fan(1), channels(20).
        if (response.Length < ChannelStatusOffset + ChannelCount + 2)
            throw new InvalidDataException("Phản hồi trạng thái BOX không đủ dữ liệu kênh.");
    }
}
