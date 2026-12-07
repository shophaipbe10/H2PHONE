using System.Text.Json;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.Workflow
{
    public sealed class RegPhoneSettingsService : IRegPhoneSettings
    {
        private readonly object _sync = new();
        private readonly string _settingsPath;
        private bool _isEnabled;

        public RegPhoneSettingsService(AppStoragePathService storagePathService)
        {
            _settingsPath = storagePathService.GetPath("Settings", "reg-phone.json");
            _isEnabled = LoadEnabledState();
        }

        public bool IsEnabled
        {
            get
            {
                lock (_sync)
                {
                    return _isEnabled;
                }
            }
        }

        public void SetEnabled(bool enabled)
        {
            lock (_sync)
            {
                string? directory = Path.GetDirectoryName(_settingsPath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(
                    _settingsPath,
                    JsonSerializer.Serialize(new SettingsFile(enabled))
                );
                _isEnabled = enabled;
            }
        }

        private bool LoadEnabledState()
        {
            try
            {
                if (!File.Exists(_settingsPath)) return false;

                SettingsFile? settings = JsonSerializer.Deserialize<SettingsFile>(
                    File.ReadAllText(_settingsPath),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
                return settings?.Enabled ?? false;
            }
            catch
            {
                return false;
            }
        }

        private sealed record SettingsFile(bool Enabled);
    }
}
