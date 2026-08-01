using System.Diagnostics;
using System.Text;

namespace H2PHONE.Server.Services.Devices
{
    public sealed class DeviceCommandService
    {
        private const int CommandTimeoutMilliseconds = 30_000;

        public async Task<string> RunAsync(
            string deviceId,
            string tool,
            string command,
            CancellationToken cancellationToken
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                throw new ArgumentException("Thiếu thiết bị.", nameof(deviceId));

            string normalizedTool = (tool ?? string.Empty).Trim().ToLowerInvariant();
            IReadOnlyList<string> arguments = ParseArguments(command ?? string.Empty);

            return normalizedTool switch
            {
                "adb" => await RunAdbAsync(deviceId, arguments, cancellationToken),
                "scrcpy" => StartScrcpy(deviceId, arguments),
                _ => throw new ArgumentException("Chỉ hỗ trợ công cụ adb hoặc scrcpy.", nameof(tool))
            };
        }

        private static async Task<string> RunAdbAsync(
            string deviceId,
            IReadOnlyList<string> commandArguments,
            CancellationToken cancellationToken
        )
        {
            string adbPath = Path.Combine(AppContext.BaseDirectory, "Resources", "adb.exe");
            if (!File.Exists(adbPath))
                throw new FileNotFoundException("Không tìm thấy adb.exe tại: " + adbPath, adbPath);

            var arguments = commandArguments.ToList();
            if (arguments.Count > 0 && arguments[0].Equals("adb", StringComparison.OrdinalIgnoreCase))
                arguments.RemoveAt(0);

            if (arguments.Count == 0)
                throw new ArgumentException("Vui lòng nhập lệnh ADB.");

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = adbPath,
                    WorkingDirectory = Path.GetDirectoryName(adbPath)!,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            process.StartInfo.ArgumentList.Add("-s");
            process.StartInfo.ArgumentList.Add(deviceId);
            foreach (string argument in arguments)
                process.StartInfo.ArgumentList.Add(argument);

            process.Start();
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(CommandTimeoutMilliseconds);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                try { process.Kill(true); } catch { }
                throw new TimeoutException("Lệnh ADB chạy quá 30 giây và đã bị dừng.");
            }

            string output = (await outputTask).Trim();
            string error = (await errorTask).Trim();
            string result = string.Join(Environment.NewLine, new[] { output, error }.Where(value => value.Length > 0));

            if (process.ExitCode != 0)
                throw new InvalidOperationException(result.Length > 0 ? result : $"ADB kết thúc với mã lỗi {process.ExitCode}.");

            return result.Length > 0 ? result : "Lệnh đã chạy thành công (không có output).";
        }

        private static string StartScrcpy(string deviceId, IReadOnlyList<string> commandArguments)
        {
            string scrcpyPath = Path.Combine(AppContext.BaseDirectory, "Resources", "scrcpy", "scrcpy.exe");
            if (!File.Exists(scrcpyPath))
                throw new FileNotFoundException("Không tìm thấy scrcpy.exe tại: " + scrcpyPath, scrcpyPath);

            var arguments = commandArguments.ToList();
            if (arguments.Count > 0 && (arguments[0].Equals("scrcpy", StringComparison.OrdinalIgnoreCase) ||
                                        arguments[0].Equals("scry", StringComparison.OrdinalIgnoreCase)))
                arguments.RemoveAt(0);

            var startInfo = new ProcessStartInfo
            {
                FileName = scrcpyPath,
                WorkingDirectory = Path.GetDirectoryName(scrcpyPath)!,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add("-s");
            startInfo.ArgumentList.Add(deviceId);
            foreach (string argument in arguments)
                startInfo.ArgumentList.Add(argument);

            Process.Start(startInfo);
            return "Đã mở scrcpy cho thiết bị.";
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
