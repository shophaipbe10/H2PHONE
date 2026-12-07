using System.Globalization;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Services.RandomInfo;

namespace H2.Server.Android.Services.Devices;

public static class DeviceBuildRandomService
{
    public static DeviceModel BuildFullRandomDevice(
        DeviceModel currentDevice,
        string? targetBrand = null
    )
    {


        string brand = string.IsNullOrWhiteSpace(targetBrand)
            ? RandomService.RandomBrand(currentDevice)
            : RandomService.NormalizeBrand(targetBrand);
        string manufacturer = RandomService.RandomManufacturer(brand);
        string model = RandomService.RandomModel(brand);
        string code = RandomService.RandomCode(brand);
        string board = RandomService.RandomBoard(brand, code);
        string product = RandomService.RandomProduct(brand, code);
        string hardware = RandomService.RandomHardware(brand, board);
        string platform = RandomService.RandomPlatform(brand, board);
        string baseband = RandomService.RandomBaseband(brand, model, board, platform);
        string sdk = RandomService.RandomSdk();
        string release = RandomService.RandomRelease(sdk);
        string securityPath = RandomService.RandomSecurityPath(sdk);
        long buildDateUtc = RandomService.RandomBuildDateUtc(securityPath);
        string buildId = RandomService.RandomBuildId(buildDateUtc);
        string buildIncremental = RandomService.RandomBuildIncremental(brand, buildDateUtc);
        string buildFlavor = RandomService.RandomBuildFlavor(product);
        string bootloader = RandomService.RandomBootloader(brand, model, code, board);
        string buildDate = RandomService.RandomBuildDate(buildDateUtc);
        string buildDateUtcText = buildDateUtc.ToString(CultureInfo.InvariantCulture);
        string buildDescription = RandomService.RandomBuildDescription(
            buildFlavor, release, buildId, buildIncremental
        );
        string buildDisplayId = RandomService.RandomBuildDisplayId(
            buildId, buildIncremental
        );
        string buildHost = RandomService.RandomBuildHost(brand);
        string fingerprint = RandomService.RandomFingerprint(
            brand, product, code, release, buildId, buildIncremental
        );
        string note = RandomService.GenerateNote();

        // Mẫu phần random full; hiện được RandomDeviceInfoAsync xử lý vì cần request.
        // SimCarrier? carrier = CarrierOptionService.FindCarrier(request);
        // Location? location = RandomService.RandomLocation(carrier?.CountryIso);
        // Gpu? gpu = GpuService.RandomGpu(manufacturer);
        // (string imei, string imei1) =

        DeviceModel result = new()
        {
            // Các field dưới đây được RandomDeviceInfoAsync gán sau khi build.
            // Giữ lại để có thể bật chế độ random full trực tiếp tại đây khi cần.
            // DeviceId = currentDevice.DeviceId,
            // PhoneType = currentDevice.PhoneType,
            // OriginOS = currentDevice.OriginOS,
            // PassSafetyNetStr = currentDevice.PassSafetyNetStr,
            // Safety_net = currentDevice.Safety_net,
            // Note = currentDevice.Note,
            // BackupNote = currentDevice.BackupNote,
            // SerialNo = RandomService.GenerateSerialNo(),
            // AndroidId = RandomService.RandomAndroidId(),
            // BlueToothMacAddress = RandomService.GenerateBluetoothMacAddress(),
            // WifiMacAddress = RandomService.GenerateWifiMacAddress(),
            // Gaid = RandomService.RandomGAID(),
            // Gsf = RandomService.RandomGSF(),
            // Imei = imei,
            // Imei1 = imei1,
            // Gpu = gpu is null ? string.Empty : $"{gpu.GLVendor}|{gpu.GLRenderer}",
            // GLVendor = gpu?.GLVendor ?? string.Empty,
            // GLRenderer = gpu?.GLRenderer ?? string.Empty,
            // Latitude = location?.Latitude ?? string.Empty,
            // Longitude = location?.Longitude ?? string.Empty,
            // ICCID, IMSI và thông tin SIM được gán từ carrier theo request.
            Baseband = baseband,
            Board = board,
            Bootloader = bootloader,
            Brand = brand,
            BuildDate = buildDate,
            BuildDateUtc = buildDateUtcText,
            BuildDescription = buildDescription,
            BuildDisplayId = buildDisplayId,
            BuildFlavor = buildFlavor,
            BuildHost = buildHost,
            BuildId = buildId,
            BuildIncremental = buildIncremental,
            Code = code,
            Fingerprint = fingerprint,
            Hardware = hardware,
            Manufacturer = manufacturer,
            Model = model,
            Platform = platform,
            Product = product,
            Release = release,
            SDK = sdk,
            SecurityPath = securityPath,
            Tags = "release-keys",
            Note = note
        };

        return result;
    }
}
