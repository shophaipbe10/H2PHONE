namespace H2.Server.Android.Services.Network
{
    public interface IModemAutoRebootSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
