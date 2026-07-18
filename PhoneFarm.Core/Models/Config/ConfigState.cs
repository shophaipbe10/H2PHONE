using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.Config
{
    public class ConfigState
    {
        public ProxySettings Proxy { get; set; } = new();

        public GmailSettings Gmail { get; set; } = new();

        public PhoneSettings Phone { get; set; } = new();
    }

    public class ProxySettings
    {
        public List<ProxyProvider> Providers { get; set; } = new();

        public List<ProxyDeviceConfig> DeviceConfigs { get; set; } = new();
    }

    public class GmailSettings
    {
        public List<GmailProvider> Providers { get; set; } = new();
    }

    public class PhoneSettings
    {
        public List<PhoneProvider> Providers { get; set; } = new();
    }

    public abstract class BaseProvider
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string ApiKey { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;

        public int Priority { get; set; }

        public bool SwitchProviderWhenAllDevicesFailed { get; set; }
    }

    public class ProxyProvider : BaseProvider
    {
        public string GetProxyUrl { get; set; } = string.Empty;

        public string ProxyResponsePath { get; set; } = string.Empty;

        public int GetProxyRetryPerProvider { get; set; } = 1;

        public int GetProxyDelaySeconds { get; set; }
    }

    public class GmailProvider : BaseProvider
    {
        public string ServiceCode { get; set; } = string.Empty;

        public string GetAccountUrl { get; set; } = string.Empty;

        public string GetOtpUrl { get; set; } = string.Empty;

        public string AccountResponsePath { get; set; } = string.Empty;

        public string RequestIdResponsePath { get; set; } = string.Empty;

        public string OtpResponsePath { get; set; } = string.Empty;

        public int GetAccountRetryPerProvider { get; set; } = 1;

        public int GetAccountDelaySeconds { get; set; }

        public int GetOtpRetryPerProvider { get; set; } = 1;

        public int GetOtpDelaySeconds { get; set; }
    }

    public class PhoneProvider : BaseProvider
    {
        public string ServiceCode { get; set; } = string.Empty;

        public string GetPhoneUrl { get; set; } = string.Empty;

        public string GetOtpUrl { get; set; } = string.Empty;

        public string PhoneResponsePath { get; set; } = string.Empty;

        public string RequestIdResponsePath { get; set; } = string.Empty;

        public string OtpResponsePath { get; set; } = string.Empty;

        public int GetPhoneRetryPerProvider { get; set; } = 1;

        public int GetPhoneDelaySeconds { get; set; }

        public int GetOtpRetryPerProvider { get; set; } = 1;

        public int GetOtpDelaySeconds { get; set; }
    }

    public class ProxyDeviceConfig
    {
        public string Id { get; set; } = string.Empty;

        public string DeviceId { get; set; } = string.Empty;

        public string ProviderId { get; set; } = string.Empty;

        public string Proxy { get; set; } = string.Empty;

        public string? Note { get; set; }

        public bool Enabled { get; set; } = true;
    }
}