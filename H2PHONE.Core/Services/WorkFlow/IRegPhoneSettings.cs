namespace H2PHONE.Core.Services.WorkFlow
{
    public interface IRegPhoneSettings
    {
        bool IsEnabled { get; }

        void SetEnabled(bool enabled);
    }
}
