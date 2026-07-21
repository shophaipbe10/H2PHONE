namespace H2PHONE.Core.Models.WorkFlow
{
    public class NodeBaseConfig
    {
        public double DelaySeconds { get; set; } = 0;
    }

    public class StartAppConfig : NodeBaseConfig
    {
        public string? PackageName { get; set; }
        public string? ActivityName { get; set; }
    }

    public class OpenWebConfigWrapper : NodeBaseConfig
    {
        public OpenWebConfig? OpenWeb { get; set; }
    }

    public class OpenWebConfig
    {
        public string? Url { get; set; }
    }

    public class InstallAppConfigWrapper : NodeBaseConfig
    {
        public InstallAppConfig? InstallApp { get; set; }
    }

    public class InstallAppConfig
    {
        /// <summary>
        /// Đường dẫn tương đối từ thư mục Resources.
        /// Ví dụ: APK/facebook.apk
        /// </summary>
        public string? ApkPath { get; set; }
    }

    public class SetProxyConfigWrapper : NodeBaseConfig
    {
        public SetProxyConfig? SetProxy { get; set; }
    }

    public class SetProxyConfig
    {
        /// <summary>
        /// Có thể nhập {{proxy}}, host:port hoặc :0 để xoá proxy.
        /// Bỏ trống thì workflow tự lấy proxy từ provider.
        /// </summary>
        public string? Proxy { get; set; }
    }

    public class TouchConfig : NodeBaseConfig
    {
        public int X { get; set; }
        public int Y { get; set; }
    }

    public class ClickElementConfig : NodeBaseConfig
    {
        public string? By { get; set; }
        public string? Value { get; set; }
        public double TimeoutSeconds { get; set; } = 5;
    }

    public class ExtractElementTextConfig : ClickElementConfig
    {
        public string? SampleInput { get; set; }
        public string? SampleOutput { get; set; }
        public string? Regex { get; set; }
        public string? SaveAs { get; set; }
    }

    public class SwipeConfig : NodeBaseConfig
    {
        public int X1 { get; set; }
        public int Y1 { get; set; }
        public int X2 { get; set; }
        public int Y2 { get; set; }
        public int Duration { get; set; } = 500;
    }

    public class PressKeyConfig : NodeBaseConfig
    {
        public int KeyCode { get; set; }
    }

    public class TypeTextConfig : NodeBaseConfig
    {
        public string? Text { get; set; }
    }

    public class ShellConfig : NodeBaseConfig
    {
        public string? Command { get; set; }
    }

    public class ApiRequestConfigWrapper : NodeBaseConfig
    {
        public ApiRequestConfig? Api { get; set; }
    }

    public class ApiRequestConfig
    {
        public string? Method { get; set; }
        public string? Url { get; set; }
        public List<ApiRequestHeader> Headers { get; set; } = new();
        public string? Body { get; set; }
        public string? SaveAs { get; set; }
        public string? ResponsePath { get; set; }
    }

    public class ApiRequestHeader
    {
        public string? Key { get; set; }
        public string? Value { get; set; }
    }

    public class SetVariableConfigWrapper : NodeBaseConfig
    {
        public SetVariableConfig? Variable { get; set; }
    }

    public class SetVariableConfig
    {
        public string? VariableName { get; set; }
        public string? Value { get; set; }
    }

    public class GetVariableConfigWrapper : NodeBaseConfig
    {
        public GetVariableConfig? GetVariable { get; set; }
    }

    public class GetVariableConfig
    {
        /// <summary>
        /// proxy | phone | phone_otp | gmail | gmail_otp
        /// </summary>
        public string? VariableType { get; set; }
    }

    public class RandomTextConfigWrapper : NodeBaseConfig
    {
        public RandomTextConfig? RandomText { get; set; }
    }

    public class RandomTextConfig
    {
        public string? VariableName { get; set; }
        public string? Mode { get; set; }
        public int MinYear { get; set; } = 1980;
        public int MaxYear { get; set; } = 2005;
        public int NumberLength { get; set; } = 4;
    }

    public class ChangePhoneConfigWrapper : NodeBaseConfig
    {
        public ChangePhoneConfig? ChangePhone { get; set; }
    }

    public class ChangePhoneConfig
    {
        public bool ResetFactory { get; set; }
        public bool ChangeDeviceInfo { get; set; } = true;

        public string? CountryCode { get; set; }
        public string? CountryName { get; set; }
        public string? CarrierName { get; set; }
        public string? CarrierMnc { get; set; }
        public string? CarrierValue { get; set; }
        public string? FixedSimCode { get; set; }

        public bool IsFakeSim { get; set; }
        public bool SelectPassSafetyNetDevice { get; set; }

        public bool IsFakeDeviceMacAddress { get; set; }
        public bool IsFakeWifiMacAddress { get; set; }

        public bool IsRemoveGGAccountOnChanger { get; set; }
        public bool IsNotWipeGGAccountOnChanger { get; set; }
        public bool IsUnInstallOnChanger { get; set; }

        public bool IsRandomCarrier { get; set; }
        public bool IsChangeTimeZone { get; set; }
        public bool IsFakeLocation { get; set; }

        public bool IsUseManualWifiName { get; set; }
        public string? WifiName { get; set; }
    }
}
