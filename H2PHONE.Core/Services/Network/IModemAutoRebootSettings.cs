namespace H2PHONE.Core.Services.Network
{
    public interface IModemAutoRebootSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
