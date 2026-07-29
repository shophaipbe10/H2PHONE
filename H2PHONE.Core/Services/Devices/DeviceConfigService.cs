using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.Devices
{
    public class DeviceConfigService
    {
        private readonly string _configDirectory;

        public DeviceConfigService()
        {
            _configDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConfigDevice");
        }

        public DeviceConfigService(string configDirectory)
        {
            _configDirectory = string.IsNullOrWhiteSpace(configDirectory)
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConfigDevice")
                : configDirectory;
        }

        public string GetDeviceConfigPath()
        {
            Directory.CreateDirectory(_configDirectory);

            return Path.Combine(_configDirectory, "configs.json");
        }

        public DeviceConfigModel LoadConfigForDevice(string serial)
        {
            string path = GetDeviceConfigPath();

            try
            {
                List<DeviceConfigModel> list = LoadConfigList(path);

                DeviceConfigModel? deviceConfigModel = list.FirstOrDefault(device =>
                    string.Equals(
                        device.Serial,
                        serial,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

                if (deviceConfigModel != null)
                {
                    CleanEmptyPackages(deviceConfigModel, list, path);
                }

                return deviceConfigModel ?? new DeviceConfigModel
                {
                    Serial = serial
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine("Load config exception: " + ex.Message);

                return new DeviceConfigModel
                {
                    Serial = serial
                };
            }
        }

        public void SaveConfigForDevice(DeviceConfigModel config)
        {
            string path = GetDeviceConfigPath();

            if (string.IsNullOrWhiteSpace(config.Serial))
            {
                throw new Exception("Serial không được để trống");
            }

            List<DeviceConfigModel> list = LoadConfigList(path);

            DeviceConfigModel? existing = list.FirstOrDefault(x =>
                string.Equals(
                    x.Serial,
                    config.Serial,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (existing == null)
            {
                list.Add(config);
            }
            else
            {
                int index = list.IndexOf(existing);
                list[index] = config;
            }

            JsonService<DeviceConfigModel>.SaveConfiguration(path, list);
        }

        public List<DeviceConfigModel> LoadAllConfigs()
        {
            string path = GetDeviceConfigPath();

            return LoadConfigList(path);
        }

        public void SaveAllConfigs(List<DeviceConfigModel> configs)
        {
            string path = GetDeviceConfigPath();

            JsonService<DeviceConfigModel>.SaveConfiguration(
                path,
                configs ?? new List<DeviceConfigModel>()
            );
        }

        private static List<DeviceConfigModel> LoadConfigList(string path)
        {
            try
            {
                List<DeviceConfigModel>? list = JsonService<DeviceConfigModel>
                    .LoadConfiguration(path);

                return list ?? new List<DeviceConfigModel>();
            }
            catch
            {
                return new List<DeviceConfigModel>();
            }
        }

        private static void CleanEmptyPackages(
            DeviceConfigModel deviceConfigModel,
            List<DeviceConfigModel> list,
            string path
        )
        {
            bool hasEmptyWipePackage =
                deviceConfigModel.Wipe_Packages != null &&
                deviceConfigModel.Wipe_Packages.Length != 0 &&
                deviceConfigModel.Wipe_Packages.Any(x => string.IsNullOrWhiteSpace(x));

            bool hasEmptyBackupPackage =
                deviceConfigModel.Backup_Packages != null &&
                deviceConfigModel.Backup_Packages.Length != 0 &&
                deviceConfigModel.Backup_Packages.Any(x => string.IsNullOrWhiteSpace(x));

            bool hasEmptyUninstallPackage =
                deviceConfigModel.Uninstall_Packages != null &&
                deviceConfigModel.Uninstall_Packages.Length != 0 &&
                deviceConfigModel.Uninstall_Packages.Any(x => string.IsNullOrWhiteSpace(x));

            if (!hasEmptyWipePackage && !hasEmptyBackupPackage && !hasEmptyUninstallPackage)
            {
                return;
            }

            deviceConfigModel.Wipe_Packages = CleanPackages(deviceConfigModel.Wipe_Packages);
            deviceConfigModel.Backup_Packages = CleanPackages(deviceConfigModel.Backup_Packages);
            deviceConfigModel.Uninstall_Packages = CleanPackages(deviceConfigModel.Uninstall_Packages);

            JsonService<DeviceConfigModel>.SaveConfiguration(path, list);
        }

        private static string[] CleanPackages(string[]? packages)
        {
            return packages?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray() ?? Array.Empty<string>();
        }
    }
}
