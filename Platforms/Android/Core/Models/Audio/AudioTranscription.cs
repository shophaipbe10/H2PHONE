namespace H2.Android.Core.Models.Audio
{
    public sealed class AudioTranscription
    {
        public string AudioPath { get; init; } = string.Empty;

        public string Text { get; init; } = string.Empty;

        public int TimeLimitSeconds { get; init; }
    }
}
