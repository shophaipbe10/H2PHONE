using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.Android;

public static class ADBCommandService
{
    private const int DefaultTimeoutMilliseconds = 30000;

    public static string RunAdbCommand(string commandline, int timeout = 0)
    {
        LogCommand(commandline);
        return ADBProcessRunner.RunCommand(GetAdbPath(), commandline, timeoutMilliseconds: timeout);
    }

    public static string RunDeviceCommand(string commandline, string deviceId)
    {
        LogCommand(commandline, deviceId);
        return ADBProcessRunner.RunCommand(GetAdbPath(), commandline, deviceId);
    }

    public static void RunDeviceCommandNoReturn(string commandline, string deviceId, int timeout = -1)
    {
        LogCommand(commandline, deviceId);
        ADBProcessRunner.RunCommandNoReturn(GetAdbPath(), commandline, deviceId, timeout);
    }

    public static Task<string> ExecuteAdbAsync(
        string deviceId,
        IEnumerable<string> commandArguments,
        int timeoutMilliseconds = DefaultTimeoutMilliseconds,
        CancellationToken cancellationToken = default)
        => ExecuteCoreAsync(GetAdbPath(), deviceId, commandArguments, timeoutMilliseconds, cancellationToken);

    public static async Task<IReadOnlyList<(string DeviceId, string State)>> ListDeviceStatesAsync(CancellationToken cancellationToken = default)
    {
        ADBProcessResult result = await ADBProcessRunner.RunAsync(
            GetAdbPath(), ["devices"], timeoutMilliseconds: 5000, cancellationToken);
        if (result.ExitCode != 0)
            throw new InvalidOperationException(result.Error);

        return result.Output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
            .Where(columns => columns.Length >= 2 && (columns[1] is "device" or "recovery") &&
                !columns[0].StartsWith("emulator-", StringComparison.OrdinalIgnoreCase))
            .Select(columns => (DeviceId: columns[0], State: columns[1]))
            .ToArray();
    }

    public static Task<string> ExecuteScrcpyAdbAsync(
        string deviceId,
        IEnumerable<string> commandArguments,
        int timeoutMilliseconds = DefaultTimeoutMilliseconds,
        CancellationToken cancellationToken = default)
        => ExecuteCoreAsync(GetScrcpyAdbPath(), deviceId, commandArguments, timeoutMilliseconds, cancellationToken);

    internal static string GetAdbPath() => GetExistingAdbPath("Resources", "adb.exe");

    internal static string GetScrcpyAdbPath() => GetExistingAdbPath("Resources", "scrcpy", "adb.exe");

    private static string GetExistingAdbPath(params string[] pathSegments)
    {
        string path = AppStoragePathService.Default.GetPath(pathSegments);
        if (!File.Exists(path)) throw new FileNotFoundException("Không tìm thấy adb.exe tại: " + path, path);
        return path;
    }

    private static async Task<string> ExecuteCoreAsync(
        string adbPath,
        string deviceId,
        IEnumerable<string> commandArguments,
        int timeoutMilliseconds,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        ArgumentNullException.ThrowIfNull(commandArguments);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutMilliseconds);

        List<string> arguments = commandArguments.Where(argument => !string.IsNullOrWhiteSpace(argument)).ToList();
        if (arguments.Count == 0) throw new ArgumentException("Lệnh ADB không được để trống.", nameof(commandArguments));

        ADBProcessResult result = await ADBProcessRunner.RunAsync(
            adbPath,
            ["-s", deviceId, .. arguments],
            timeoutMilliseconds,
            cancellationToken
        );

        string output = result.Output.Trim();
        string error = result.Error.Trim();
        string commandResult = string.Join(Environment.NewLine, new[] { output, error }.Where(value => value.Length > 0));
        if (result.ExitCode != 0)
            throw new InvalidOperationException(commandResult.Length > 0 ? commandResult : $"ADB kết thúc với mã lỗi {result.ExitCode}.");
        return commandResult;
    }

    private static void LogCommand(string commandline, string deviceId = "")
    {
        Console.WriteLine(string.IsNullOrWhiteSpace(deviceId)
            ? "adb " + commandline
            : "adb -s " + deviceId + " " + commandline);
    }
}
