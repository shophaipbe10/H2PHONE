namespace H2PHONE.Core.Services.Network
{
    public interface IModemRebootService
    {
        Task<ModemRebootResult> RebootAsync(
            CancellationToken cancellationToken = default
        );
    }
}
