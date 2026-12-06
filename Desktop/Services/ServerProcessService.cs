using System.Diagnostics;

namespace H2.Desktop.Services;

public sealed class ServerProcessService : IDisposable
{
    public const string ServerUrl = "https://localhost:7167";

    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    private Process? _serverProcess;
    private bool _isOwnedProcess;

    public async Task<int?> GetRunningWorkflowCountAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            string[]? deviceIds = await System.Net.Http.Json.HttpClientJsonExtensions
                .GetFromJsonAsync<string[]>(
                    _httpClient,
                    $"{ServerUrl}/api/workflows/running",
                    cancellationToken
                );
            return deviceIds?.Length ?? 0;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task StartAsync(
        CancellationToken cancellationToken = default)
    {
        // Nếu server đã được chạy bên ngoài thì sử dụng luôn.
        if (await IsServerReadyAsync(cancellationToken))
        {
            return;
        }

        string solutionRoot = GetSolutionRoot();

        string serverProjectPath = Path.Combine(
            solutionRoot,
            "Server",
            "H2.Server.csproj"
        );

        if (!File.Exists(serverProjectPath))
        {
            throw new FileNotFoundException(
                $"Không tìm thấy Server project: {serverProjectPath}"
            );
        }

        await BuildServerAsync(solutionRoot, serverProjectPath, cancellationToken);

        string serverExecutable = Path.Combine(solutionRoot, "Server", "bin", "Debug", "net8.0", "H2.Server.exe");
        if (!File.Exists(serverExecutable))
            throw new FileNotFoundException("Không tìm thấy H2.Server sau khi build.", serverExecutable);

        ProcessStartInfo startInfo = new()
        {
            FileName = serverExecutable,
            WorkingDirectory = Path.GetDirectoryName(serverExecutable)!,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.Environment["ASPNETCORE_URLS"] = ServerUrl;
        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";

        _serverProcess = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        _serverProcess.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Debug.WriteLine($"[SERVER] {args.Data}");
            }
        };

        _serverProcess.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Debug.WriteLine($"[SERVER ERROR] {args.Data}");
            }
        };

        if (!_serverProcess.Start())
        {
            throw new InvalidOperationException(
                "Không thể khởi động H2.Server."
            );
        }

        _isOwnedProcess = true;

        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();

        await WaitForServerAsync(cancellationToken);
    }

    private static async Task BuildServerAsync(string solutionRoot, string projectPath,
        CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = solutionRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add("build");
        start.ArgumentList.Add(projectPath);
        start.ArgumentList.Add("--nologo");

        using Process build = Process.Start(start) ??
            throw new InvalidOperationException("Không thể chạy dotnet build cho H2.Server.");
        Task<string> output = build.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> error = build.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await build.WaitForExitAsync(cancellationToken);
            string messages = (await output) + Environment.NewLine + (await error);
            if (build.ExitCode != 0)
                throw new InvalidOperationException("Build H2.Server thất bại: " + messages);
        }
        catch (OperationCanceledException)
        {
            if (!build.HasExited) build.Kill(entireProcessTree: true);
            throw;
        }
    }

    private static string GetSolutionRoot()
    {
        // Desktop/bin/Debug/net8.0-windows → thư mục solution.
        return Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                ".."
            )
        );
    }

    private async Task WaitForServerAsync(
        CancellationToken cancellationToken)
    {
        DateTime timeoutAt = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < timeoutAt)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_serverProcess?.HasExited == true)
            {
                throw new InvalidOperationException(
                    $"Server đã dừng với mã lỗi {_serverProcess.ExitCode}."
                );
            }

            if (await IsServerReadyAsync(cancellationToken))
            {
                return;
            }

            await Task.Delay(300, cancellationToken);
        }

        throw new TimeoutException(
            "Server không khởi động trong vòng 30 giây."
        );
    }

    private async Task<bool> IsServerReadyAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response =
                await _httpClient.GetAsync(
                    $"{ServerUrl}/health",
                    cancellationToken
                );

            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public void Stop()
    {
        if (!_isOwnedProcess ||
            _serverProcess is null ||
            _serverProcess.HasExited)
        {
            return;
        }

        try
        {
            // Server tự đóng các port proxy mà nó sở hữu; giữ ADB daemon dùng chung.
            using CancellationTokenSource shutdownTimeout = new(TimeSpan.FromSeconds(1));
            using HttpResponseMessage response = _httpClient
                .PostAsync($"{ServerUrl}/internal/shutdown", null, shutdownTimeout.Token)
                .GetAwaiter().GetResult();
            if (!_serverProcess.WaitForExit(1000))
                _serverProcess.Kill(entireProcessTree: true);
            _serverProcess.WaitForExit(500);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"Không thể dừng Server: {exception.Message}"
            );
            try { if (!_serverProcess.HasExited) _serverProcess.Kill(entireProcessTree: true); }
            catch (Exception) { }
        }
    }

    public void Dispose()
    {
        Stop();

        _serverProcess?.Dispose();
        _httpClient.Dispose();
    }
}
