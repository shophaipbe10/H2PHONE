namespace H2.Server.Android.Requests.Devices
{
    public class RandomDeviceRequest
    {
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public string? Release { get; set; }

        public string? CountryCode { get; set; }
        public string? CountryName { get; set; }
        public string? CarrierName { get; set; }
        public string? CarrierMnc { get; set; }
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
        public bool IsAutoRandom { get; set; }
        public bool SetMediaVolumeAfterChange { get; set; }

        public string? WifiName { get; set; }
    }
}
