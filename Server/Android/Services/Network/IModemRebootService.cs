namespace H2.Server.Android.Services.Network
{
    public interface IModemRebootService
    {
        Task<ModemRebootResult> RebootAsync(
            CancellationToken cancellationToken = default
        );
    }
}
