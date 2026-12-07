namespace H2.Server.Android.Models.RandomInfo;

public class CountryOptionResponse
{
    public string CountryName { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
}

public class CarrierOptionResponse
{
    public string Name { get; set; } = string.Empty;
    public string Mcc { get; set; } = string.Empty;
    public string Mnc { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
}
