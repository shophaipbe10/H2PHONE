using System.Diagnostics;
using System.Text;

namespace H2.Android.Core.Services.Android;

internal readonly record struct ADBProcessResult(int ExitCode, string Output, string Error);

internal static class ADBProcessRunner
{
    public static string RunCommand(string adbPath, string commandArguments, string deviceId = "", int timeoutMilliseconds = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(timeoutMilliseconds);

        using Process process = new()
        {
            StartInfo = CreateStartInfo(adbPath, BuildRawArguments(commandArguments, deviceId), redirectOutput: true)
        };
        process.Start();
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();

        if (!(timeoutMilliseconds == 0 ? WaitWithoutTimeout(process) : process.WaitForExit(timeoutMilliseconds)))
        {
            KillAndWaitAsync(process).AsTask().GetAwaiter().GetResult();
            DrainOutputAsync(outputTask, errorTask).GetAwaiter().GetResult();
            return "PROCESS TIMEOUT";
        }

        Task.WhenAll(outputTask, errorTask).GetAwaiter().GetResult();
        if (timeoutMilliseconds == 0) return outputTask.Result;

        string output = outputTask.Result.Trim();
        string error = errorTask.Result.Trim();
        return error.Length > 0 ? error : output;
    }

    public static void RunCommandNoReturn(string adbPath, string commandArguments, string deviceId = "", int timeoutMilliseconds = -1)
    {
        try
        {
            using Process process = new()
            {
                StartInfo = CreateStartInfo(adbPath, BuildRawArguments(commandArguments, deviceId), redirectOutput: false)
            };
            process.Start();
            if (!(timeoutMilliseconds == -1 ? WaitWithoutTimeout(process) : process.WaitForExit(timeoutMilliseconds)))
                KillAndWaitAsync(process).AsTask().GetAwaiter().GetResult();
        }
        catch
        {
        }
    }

    public static async Task<ADBProcessResult> RunAsync(
        string adbPath,
        IEnumerable<string> arguments,
        int timeoutMilliseconds = 30000,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutMilliseconds);
        using Process process = CreateProcess(adbPath, arguments);
        process.Start();

        using CancellationTokenSource timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeoutMilliseconds);
        CancellationToken waitToken = timeoutSource.Token;
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync(waitToken);
        Task<string> errorTask = process.StandardError.ReadToEndAsync(waitToken);

        try
        {
            await process.WaitForExitAsync(waitToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            await KillAndWaitAsync(process).ConfigureAwait(false);
            await DrainOutputAsync(outputTask, errorTask).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested) throw;
            throw new TimeoutException($"ADB chạy quá {timeoutMilliseconds / 1000.0:0.###} giây và đã bị dừng.");
        }

        await Task.WhenAll(outputTask, errorTask).ConfigureAwait(false);
        return new ADBProcessResult(process.ExitCode, outputTask.Result, errorTask.Result);
    }

    public static Process Start(string adbPath, IEnumerable<string> arguments, DataReceivedEventHandler outputReceived)
    {
        Process process = CreateProcess(adbPath, arguments);
        process.OutputDataReceived += outputReceived;
        process.ErrorDataReceived += outputReceived;
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    public static async ValueTask StopAsync(Process process)
    {
        await KillAndWaitAsync(process).ConfigureAwait(false);
        process.Dispose();
    }

    private static Process CreateProcess(string adbPath, IEnumerable<string> arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adbPath);
        ArgumentNullException.ThrowIfNull(arguments);
        if (!File.Exists(adbPath)) throw new FileNotFoundException("Không tìm thấy adb.exe tại: " + adbPath, adbPath);

        ProcessStartInfo startInfo = CreateStartInfo(adbPath, null, redirectOutput: true);
        foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);
        return new Process { StartInfo = startInfo };
    }

    private static ProcessStartInfo CreateStartInfo(string adbPath, string? arguments, bool redirectOutput)
    {
        return new ProcessStartInfo
        {
            FileName = adbPath,
            WorkingDirectory = Path.GetDirectoryName(adbPath),
            Arguments = arguments ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput,
            StandardOutputEncoding = redirectOutput ? Encoding.UTF8 : null,
            StandardErrorEncoding = redirectOutput ? Encoding.UTF8 : null
        };
    }

    private static string BuildRawArguments(string commandArguments, string deviceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandArguments);
        if (string.IsNullOrWhiteSpace(deviceId)) return commandArguments;
        if (deviceId.Any(char.IsWhiteSpace) || deviceId.IndexOfAny(['"', '\r', '\n']) >= 0)
            throw new ArgumentException("DeviceId không hợp lệ.", nameof(deviceId));
        return "-s " + deviceId + " " + commandArguments;
    }

    private static bool WaitWithoutTimeout(Process process)
    {
        process.WaitForExit();
        return true;
    }

    private static async ValueTask KillAndWaitAsync(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { }
    }

    private static async Task DrainOutputAsync(params Task<string>[] tasks)
    {
        try { await Task.WhenAll(tasks).ConfigureAwait(false); } catch { }
    }
}
