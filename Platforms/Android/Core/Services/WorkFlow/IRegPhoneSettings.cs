namespace H2.Android.Core.Services.WorkFlow
{
    public interface IRegPhoneSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
