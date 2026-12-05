namespace H2.Android.Core.Services.Network
{
    public interface IModemAutoRebootSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
