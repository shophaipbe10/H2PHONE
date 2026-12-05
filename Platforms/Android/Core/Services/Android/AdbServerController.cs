namespace H2.Android.Core.Services.Android;

public sealed class AdbServerController : IAdbServerController
{
    public async Task RestartAsync(CancellationToken cancellationToken)
    {
        await RunCheckedAsync(["kill-server"], cancellationToken);
        await RunCheckedAsync(["start-server"], cancellationToken);
        await RunCheckedAsync(["devices"], cancellationToken);
    }

    private static async Task RunCheckedAsync(
        string[] arguments,
        CancellationToken cancellationToken
    )
    {
        ADBProcessResult result = await ADBProcessRunner.RunAsync(
            ADBCommandService.GetAdbPath(),
            arguments,
            timeoutMilliseconds: 10_000,
            cancellationToken
        );
        if (result.ExitCode == 0) return;

        string error = string.IsNullOrWhiteSpace(result.Error)
            ? result.Output.Trim()
            : result.Error.Trim();
        throw new InvalidOperationException(
            error.Length > 0
                ? error
                : $"ADB server command failed with exit code {result.ExitCode}."
        );
    }
}

