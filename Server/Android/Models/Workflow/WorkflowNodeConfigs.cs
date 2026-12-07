namespace H2.Server.Android.Models.Workflow
{
    public class NodeBaseConfig
    {
        public double DelaySeconds { get; set; } = 0;

        public bool NotifyTelegramOnError { get; set; }

        public bool RetryUntilSuccess { get; set; }

        public bool RestartCycleOnError { get; set; }

        public bool StopAllLoopsOnError { get; set; }

        public bool RunDefaultWorkflowOnError { get; set; }

        public bool CheckOnlineFromThisNode { get; set; }

        public bool IsCycleCompletionNode { get; set; }
        public bool IncrementAccountActivity { get; set; }

        public bool IsChildWorkflowTriggerNode { get; set; }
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

    public class CheckApkDownloadConfigWrapper : NodeBaseConfig
    {
        public CheckApkDownloadConfig? CheckApkDownload { get; set; }
    }

    public class CheckApkDownloadConfig
    {
        public string? FileName { get; set; }
    }

    public class ProxyNodeConfigWrapper : NodeBaseConfig
    {
        public ProxyNodeConfig? Proxy { get; set; }
    }

    public class ProxyNodeConfig
    {
        public string? Action { get; set; }
        public string? Value { get; set; }
        public bool CheckDuplicate { get; set; }
        public List<string> DuplicateRunTypes { get; set; } = ["reg", "login"];

        public bool ShouldCheckDuplicate(string? runType) =>
            CheckDuplicate && string.Equals(Action, "get_and_set", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(runType) ||
             (DuplicateRunTypes?.Any(type => string.Equals(type, runType, StringComparison.OrdinalIgnoreCase)) == true));
    }

    public class ConnectWifiConfigWrapper : NodeBaseConfig
    {
        public ConnectWifiConfig? ConnectWifi { get; set; }
    }

    public class ConnectWifiConfig
    {
        public string? Ssid { get; set; }
        public string? Password { get; set; }
        public bool CheckInternetAndReboot { get; set; } = true;
        public int RebootAfterConsecutiveFailures { get; set; } = 2;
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
        public bool AutoScroll { get; set; }
        public int MaxScrollAttempts { get; set; } = 5;
    }

    public class RepeatRecaptchaConfigWrapper : NodeBaseConfig
    {
        public RepeatRecaptchaConfig? RepeatRecaptcha { get; set; }
    }

    public class JoinFlowConfigWrapper : NodeBaseConfig
    {
        public JoinFlowConfig? JoinFlow { get; set; }
    }

    public class JoinFlowConfig
    {
        public List<string> WorkflowIds { get; set; } = new();
    }

    public class RepeatRecaptchaConfig
    {
        public string? WorkflowId { get; set; }
        public int MaxAttempts { get; set; } = 3;
        public string? StopBy { get; set; }
        public string? StopValue { get; set; }
        public double DelayBetweenAttemptsSeconds { get; set; }
        public bool PressBackBeforeRetry { get; set; }
        public string? RetryClickBy { get; set; }
        public string? RetryClickValue { get; set; }
    }

    public class CheckInviteCodeConfig : ClickElementConfig
    {
        public string? ExpectedCode { get; set; }
        public int ScrollAttempts { get; set; } = 1;
    }

    public class QuotaLinkItem
    {
        public string? Url { get; set; }
        public int Target { get; set; }
        public int? MinTarget { get; set; }
        public int? MaxTarget { get; set; }
    }

    public class SaveDataConfigWrapper : NodeBaseConfig
    {
        public SaveDataConfig? SaveData { get; set; }
    }

    public class SaveDataConfig
    {
        public string? VariableName { get; set; } = "data";
    }

    public class WorkflowCycleConfigWrapper : NodeBaseConfig
    {
        public WorkflowCycleConfig? WorkflowCycle { get; set; }
    }

    public class WorkflowCycleConfig
    {
        public string? Mode { get; set; } = "random";
        public int MaxConsecutiveErrors { get; set; } = 3;
        public bool AutoRestartAfterErrors { get; set; }
        public double ErrorRestartDelayMinutes { get; set; } = 0;
        public double DelayBetweenCyclesSeconds { get; set; } = 0;
        public string? CodeConfigId { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("linkConfigId")]
        [System.Text.Json.Serialization.JsonIgnore(
            Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        )]
        public string? LegacyCodeConfigId
        {
            get => null;
            set => CodeConfigId ??= value;
        }
        public int TelegramProgressInterval { get; set; }
        public bool AutoContinueNextDay { get; set; }
        public string? WaitingWorkflowId { get; set; }
        public bool EnableChildWorkflowTrigger { get; set; }
        public string? ScheduleConfigId { get; set; }
        public string DefaultRunType { get; set; } = "reg";
        public string LoginAccountType { get; set; } = "gmail";
        public string? DefaultWorkflowId { get; set; }
        public string? DefaultChildWorkflowId { get; set; }
        public List<WorkflowCycleRule> Rules { get; set; } = new();
        public WorkflowCycleRule? TriggerRule { get; set; }
        public List<WorkflowCycleLink> Links { get; set; } = new();
    }

    public class WorkflowCycleLink : QuotaLinkItem
    {
        public int CycleLength { get; set; } = 20;
        public bool EnableChildWorkflowTrigger { get; set; }
        public string? DefaultWorkflowId { get; set; }
        public string? DefaultChildWorkflowId { get; set; }
        public List<WorkflowCycleRule> Rules { get; set; } = new();
        public WorkflowCycleRule? TriggerRule { get; set; }
    }

    public class WorkflowCycleRule
    {
        public bool Enabled { get; set; } = true;
        public string? ScheduleGroupId { get; set; }
        public string? Positions { get; set; }
        public string RunType { get; set; } = "reg";
        public string LoginAccountType { get; set; } = "gmail";
        public string? CodeConfigId { get; set; }
        public string? CodeValue { get; set; }
        public string? WorkflowId { get; set; }
        public string? ChildWorkflowId { get; set; }
        public string? TriggerNodeType { get; set; }
    }

    public class ExtractElementConfig : ClickElementConfig
    {
        public string? SampleInput { get; set; }
        public string? SampleOutput { get; set; }
        public string? Regex { get; set; }
        public string? SaveAs { get; set; }
        public string? FallbackValue { get; set; }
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
        public string? Mode { get; set; } = "randomAll";
        public int MinYear { get; set; } = 1980;
        public int MaxYear { get; set; } = 2005;
        public int NumberLength { get; set; } = 4;
    }

    public class CaptchaConfigWrapper : NodeBaseConfig
    {
        public CaptchaConfig? Captcha { get; set; }
    }

    public class CaptchaConfig
    {
        public string? VariableName { get; set; } = "captchaText";
        public int TimeLimitSeconds { get; set; } = 10;
        public bool PlayAudioOnComputer { get; set; }
        // Read existing saved workflows; new configurations use RestartCycleOnError.
        public bool FailOnEmpty { get; set; }
    }

    public class ChangePhoneConfigWrapper : NodeBaseConfig
    {
        public ChangePhoneConfig? ChangePhone { get; set; }
    }

    public class ChangePhoneConfig
    {
        public bool ResetFactory { get; set; }
        public bool SetMediaVolumeAfterChange { get; set; }

        public string? CountryCode { get; set; }
        public string? CountryName { get; set; }
        public string? CarrierName { get; set; }
        public string? CarrierMnc { get; set; }
        public string? CarrierValue { get; set; }
        public string? FixedSimCode { get; set; }

        public bool IsAutoRandom { get; set; }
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
