namespace H2.Server.Android.Services.Workflow
{
    public interface IRegPhoneSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
