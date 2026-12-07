using System.Text;
using H2.Server.Android.Services.Adb;

namespace H2.Server.Android.Services.Devices
{
    public sealed class DeviceCommandService
    {
        private const int CommandTimeoutMilliseconds = 30_000;
        private const string WallpaperDevicePath = "/sdcard/Pictures/anhnen.jpg";

        public async Task<string> RunAsync(
            string deviceId,
            string command,
            CancellationToken cancellationToken
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                throw new ArgumentException("Thiếu thiết bị.", nameof(deviceId));

            IReadOnlyList<string> arguments = ParseArguments(command ?? string.Empty);
            var normalizedArguments = arguments.ToList();
            if (normalizedArguments.Count > 0 && normalizedArguments[0].Equals("adb", StringComparison.OrdinalIgnoreCase))
                normalizedArguments.RemoveAt(0);

            if (normalizedArguments.Count == 0)
                throw new ArgumentException("Vui lòng nhập lệnh ADB.");

            string output = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                normalizedArguments,
                timeoutMilliseconds: CommandTimeoutMilliseconds,
                cancellationToken: cancellationToken
            );
            return output.Length > 0
                ? output
                : "Lệnh đã chạy thành công (không có output).";
        }

        public async Task<string> OpenWallpaperPickerAsync(
            string deviceId,
            string wallpaperPath,
            CancellationToken cancellationToken
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                throw new ArgumentException("Thiếu thiết bị.", nameof(deviceId));
            if (string.IsNullOrWhiteSpace(wallpaperPath) || !File.Exists(wallpaperPath))
                throw new FileNotFoundException("Không tìm thấy ảnh nền mặc định.", wallpaperPath);

            await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["push", wallpaperPath, WallpaperDevicePath],
                timeoutMilliseconds: CommandTimeoutMilliseconds,
                cancellationToken: cancellationToken
            );

            string output = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                [
                    "shell", "am", "start",
                    "-a", "android.intent.action.ATTACH_DATA",
                    "-d", $"file://{WallpaperDevicePath}",
                    "-t", "image/jpeg"
                ],
                timeoutMilliseconds: CommandTimeoutMilliseconds,
                cancellationToken: cancellationToken
            );

            return output.Length > 0
                ? output
                : "Đã đẩy ảnh và mở giao diện đặt hình nền.";
        }

        private static IReadOnlyList<string> ParseArguments(string command)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            char? quote = null;

            for (int index = 0; index < command.Length; index++)
            {
                char character = command[index];
                if (quote.HasValue)
                {
                    if (character == quote.Value) quote = null;
                    else if (character == '\\' && index + 1 < command.Length && command[index + 1] == quote.Value)
                        current.Append(command[++index]);
                    else current.Append(character);
                }
                else if (character is '\'' or '"') quote = character;
                else if (char.IsWhiteSpace(character))
                {
                    if (current.Length > 0) { result.Add(current.ToString()); current.Clear(); }
                }
                else current.Append(character);
            }

            if (quote.HasValue) throw new ArgumentException("Lệnh có dấu nháy chưa đóng.");
            if (current.Length > 0) result.Add(current.ToString());
            return result;
        }
    }
}
