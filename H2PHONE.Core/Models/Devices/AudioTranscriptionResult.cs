namespace H2PHONE.Core.Models.Devices
{
    public sealed class AudioTranscriptionResult
    {
        public string AudioPath { get; init; } = string.Empty;

        public string Text { get; init; } = string.Empty;

        public int TimeLimitSeconds { get; init; }
    }
}
