namespace H2PHONE.Core.Services.Android
{
    public interface IAudioTranscriptionService
    {
        Task<string> TranscribeEnglishAsync(
            string audioPath,
            CancellationToken cancellationToken = default
        );
    }
}
