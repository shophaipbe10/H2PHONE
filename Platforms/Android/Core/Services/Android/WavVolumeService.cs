using System.Buffers.Binary;
using System.Text;

namespace H2.Android.Core.Services.Android;

internal static class WavVolumeService
{
    public static void AmplifyQuietRecording(string path)
    {
        const int targetPeak = 28000;
        const double maximumGain = 64;
        using FileStream stream = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using BinaryReader reader = new(stream, Encoding.ASCII, leaveOpen: true);
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "RIFF") return;
        reader.ReadUInt32();
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "WAVE") return;

        bool pcm16 = false;
        long dataStart = -1;
        uint dataSize = 0;
        while (stream.Position + 8 <= stream.Length)
        {
            string chunkId = Encoding.ASCII.GetString(reader.ReadBytes(4));
            uint chunkSize = reader.ReadUInt32();
            long nextChunk = stream.Position + chunkSize + (chunkSize & 1);
            if (nextChunk > stream.Length) return;
            if (chunkId == "fmt " && chunkSize >= 16)
            {
                pcm16 = reader.ReadUInt16() == 1;
                stream.Position += 12;
                pcm16 &= reader.ReadUInt16() == 16;
            }
            else if (chunkId == "data")
            {
                dataStart = stream.Position;
                dataSize = chunkSize;
            }
            stream.Position = nextChunk;
        }
        if (!pcm16 || dataStart < 0 || dataSize < 2 || dataSize % 2 != 0) return;

        byte[] buffer = new byte[64 * 1024];
        int peak = 0;
        long remaining = dataSize;
        stream.Position = dataStart;
        while (remaining > 0)
        {
            int count = (int)Math.Min(buffer.Length, remaining);
            stream.ReadExactly(buffer.AsSpan(0, count));
            for (int offset = 0; offset + 1 < count; offset += 2)
                peak = Math.Max(peak, Math.Abs((int)BinaryPrimitives.ReadInt16LittleEndian(buffer.AsSpan(offset, 2))));
            remaining -= count;
        }
        if (peak == 0 || peak >= targetPeak) return;
        double gain = Math.Min(maximumGain, (double)targetPeak / peak);
        remaining = dataSize;
        stream.Position = dataStart;
        while (remaining > 0)
        {
            int count = (int)Math.Min(buffer.Length, remaining);
            stream.ReadExactly(buffer.AsSpan(0, count));
            for (int offset = 0; offset + 1 < count; offset += 2)
            {
                short sample = BinaryPrimitives.ReadInt16LittleEndian(buffer.AsSpan(offset, 2));
                short amplified = (short)Math.Clamp(Math.Round(sample * gain), short.MinValue, short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(offset, 2), amplified);
            }
            stream.Position -= count;
            stream.Write(buffer, 0, count);
            remaining -= count;
        }
    }
}
