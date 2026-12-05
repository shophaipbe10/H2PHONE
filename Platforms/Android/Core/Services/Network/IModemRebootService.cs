namespace H2.Android.Core.Services.Network
{
    public interface IModemRebootService
    {
        Task<ModemRebootResult> RebootAsync(
            CancellationToken cancellationToken = default
        );
    }
}
