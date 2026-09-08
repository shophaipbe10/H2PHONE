using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.Network;
using Xunit;

namespace H2PHONE.Core.Tests.Services.Network;

public sealed class ModemAutoRebootSettingsServiceTests
{
    [Fact]
    public void Defaults_to_enabled_when_no_settings_file_exists()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            ModemAutoRebootSettingsService settings = new(
                new AppStoragePathService(directory)
            );

            Assert.True(settings.IsEnabled);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Persists_disabled_state_for_the_next_service_instance()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            AppStoragePathService paths = new(directory);
            ModemAutoRebootSettingsService first = new(paths);
            first.SetEnabled(false);

            ModemAutoRebootSettingsService reloaded = new(paths);

            Assert.False(reloaded.IsEnabled);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            $"h2phone-auto-reboot-{Guid.NewGuid():N}"
        );
        Directory.CreateDirectory(path);
        return path;
    }
}
