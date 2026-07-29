using System.Text;
using Whisper.net;

namespace H2PHONE.Core.Services.Android
{
    public sealed class WhisperNetAudioTranscriptionService :
        IAudioTranscriptionService,
        IDisposable
    {
        private readonly WhisperFactory _factory;
        private bool _disposed;

        public WhisperNetAudioTranscriptionService(string? modelPath = null)
        {
            string resolvedModelPath = modelPath ?? Path.Combine(
                AppContext.BaseDirectory,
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

            await using FileStream audioStream = File.OpenRead(audioPath);
            StringBuilder text = new();

            await foreach (
                SegmentData segment in processor.ProcessAsync(
                    audioStream,
                    cancellationToken
                )
            )
            {
                text.Append(segment.Text);
            }

            return text.ToString().Trim();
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
