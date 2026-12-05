using System.Text;
using Whisper.net;

using H2.Android.Core.Services.Files;

namespace H2.Android.Core.Services.Android
{
    public sealed class WhisperTranscriptionService :
        IDisposable
    {
        private readonly WhisperFactory _factory;
        private bool _disposed;

        public WhisperTranscriptionService(string? modelPath = null)
        {
            string resolvedModelPath = modelPath ?? AppStoragePathService.Default.GetPath(
                "Resources",
                "whisper",
                "ggml-base.en.bin"
            );

            if (!File.Exists(resolvedModelPath))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy Whisper model tại: " + resolvedModelPath,
                    resolvedModelPath
                );
            }

            _factory = WhisperFactory.FromPath(resolvedModelPath);
        }

        public async Task<string> TranscribeEnglishAsync(
            string audioPath,
            CancellationToken cancellationToken = default
        )
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(audioPath))
            {
                throw new ArgumentException("Thiếu đường dẫn âm thanh.", nameof(audioPath));
            }

            if (!File.Exists(audioPath))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy file âm thanh tại: " + audioPath,
                    audioPath
                );
            }

            using WhisperProcessor processor = _factory
                .CreateBuilder()
                .WithLanguage("en")
                .Build();

            using Stream audioStream = CreateWhisperAudioStream(audioPath);
            if (IsNearlySilent(audioStream))
                return string.Empty;

            StringBuilder transcriptionBuilder = new();

            await foreach (
                SegmentData segment in processor.ProcessAsync(
                    audioStream,
                    cancellationToken
                )
            )
            {
                transcriptionBuilder.Append(segment.Text);
            }

            return transcriptionBuilder.ToString().Trim();
        }

        private static bool IsNearlySilent(Stream audioStream)
        {
            // CreateWhisperAudioStream always produces 16-bit mono PCM with a 44-byte WAV header.
            // Whisper can invent words from silence, so do not use that output as a successful result.
            const int wavHeaderBytes = 44;
            const double minimumRms = 20;
            audioStream.Position = wavHeaderBytes;
            using BinaryReader reader = new(audioStream, Encoding.UTF8, leaveOpen: true);
            double sumOfSquares = 0;
            long sampleCount = 0;
            while (audioStream.Position + sizeof(short) <= audioStream.Length)
            {
                short sample = reader.ReadInt16();
                sumOfSquares += (double)sample * sample;
                sampleCount++;
            }
            audioStream.Position = 0;
            return sampleCount == 0 || Math.Sqrt(sumOfSquares / sampleCount) < minimumRms;
        }

        private static Stream CreateWhisperAudioStream(string audioPath)
        {
            const int whisperSampleRate = 16000;

            using FileStream input = File.OpenRead(audioPath);
            using BinaryReader reader = new(input, Encoding.UTF8, leaveOpen: true);

            if (new string(reader.ReadChars(4)) != "RIFF")
                throw new InvalidDataException("File ghi âm không phải định dạng WAV RIFF.");

            reader.ReadUInt32();
            if (new string(reader.ReadChars(4)) != "WAVE")
                throw new InvalidDataException("File ghi âm không phải định dạng WAV.");

            ushort audioFormat = 0;
            ushort channels = 0;
            int sampleRate = 0;
            ushort bitsPerSample = 0;
            byte[]? audioData = null;

            while (input.Position + 8 <= input.Length)
            {
                string chunkId = new(reader.ReadChars(4));
                uint chunkSize = reader.ReadUInt32();
                long nextChunk = input.Position + chunkSize + (chunkSize & 1);

                if (nextChunk > input.Length)
                    throw new InvalidDataException("File WAV bị thiếu dữ liệu.");

                if (chunkId == "fmt ")
                {
                    if (chunkSize < 16)
                        throw new InvalidDataException("Header âm thanh WAV không hợp lệ.");

                    audioFormat = reader.ReadUInt16();
                    channels = reader.ReadUInt16();
                    sampleRate = reader.ReadInt32();
                    reader.ReadUInt32();
                    reader.ReadUInt16();
                    bitsPerSample = reader.ReadUInt16();
                }
                else if (chunkId == "data")
                {
                    audioData = reader.ReadBytes(checked((int)chunkSize));
                }

                input.Position = nextChunk;
            }

            if (audioFormat != 1 || channels == 0 || sampleRate <= 0 ||
                bitsPerSample != 16 || audioData == null)
            {
                throw new InvalidDataException(
                    "Whisper chỉ hỗ trợ WAV PCM 16-bit; file ghi âm không đúng định dạng."
                );
            }

            int frameSize = channels * sizeof(short);
            int inputFrameCount = audioData.Length / frameSize;
            int outputSampleCount = (int)((long)inputFrameCount * whisperSampleRate / sampleRate);
            short[] outputSamples = new short[outputSampleCount];

            for (int outputIndex = 0; outputIndex < outputSampleCount; outputIndex++)
            {
                double sourcePosition = (double)outputIndex * sampleRate / whisperSampleRate;
                int firstFrame = Math.Min((int)sourcePosition, inputFrameCount - 1);
                int secondFrame = Math.Min(firstFrame + 1, inputFrameCount - 1);
                double fraction = sourcePosition - firstFrame;
                double firstSample = ReadMonoSample(audioData, firstFrame, channels);
                double secondSample = ReadMonoSample(audioData, secondFrame, channels);
                outputSamples[outputIndex] = (short)Math.Clamp(
                    Math.Round(firstSample + ((secondSample - firstSample) * fraction)),
                    short.MinValue,
                    short.MaxValue
                );
            }

            MemoryStream output = new();
            using (BinaryWriter writer = new(output, Encoding.UTF8, leaveOpen: true))
            {
                int dataSize = outputSamples.Length * sizeof(short);
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((ushort)1);
                writer.Write((ushort)1);
                writer.Write(whisperSampleRate);
                writer.Write(whisperSampleRate * sizeof(short));
                writer.Write((ushort)sizeof(short));
                writer.Write((ushort)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                foreach (short sample in outputSamples)
                    writer.Write(sample);
            }

            output.Position = 0;
            return output;
        }

        private static double ReadMonoSample(
            byte[] audioData,
            int frameIndex,
            int channels
        )
        {
            int offset = frameIndex * channels * sizeof(short);
            double sum = 0;

            for (int channel = 0; channel < channels; channel++)
                sum += BitConverter.ToInt16(audioData, offset + channel * sizeof(short));

            return sum / channels;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _factory.Dispose();
            _disposed = true;
        }
    }
}
