using System.Diagnostics;

namespace H2PHONE.Desktop.Services;

public sealed class WebProcessService : IDisposable
{
    public const string WebUrl = "http://127.0.0.1:5173";

    private readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(1)
    };

    private Process? _webProcess;
    private bool _isOwnedProcess;
    private bool _disposed;

    public async Task StartAsync(
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        // Nếu Web đang chạy sẵn thì không khởi động thêm.
        if (await IsWebReadyAsync(cancellationToken))
        {
            return;
        }

        string solutionRoot = GetSolutionRoot();

        string webDirectory = Path.Combine(
            solutionRoot,
            "H2PHONE.Web"
        );

        string packageJsonPath = Path.Combine(
            webDirectory,
            "package.json"
        );

        string nodeModulesPath = Path.Combine(
            webDirectory,
            "node_modules"
        );

        if (!Directory.Exists(webDirectory))
        {
            throw new DirectoryNotFoundException(
                $"Không tìm thấy thư mục Web:\n{webDirectory}"
            );
        }

        if (!File.Exists(packageJsonPath))
        {
            throw new FileNotFoundException(
                $"Không tìm thấy package.json:\n{packageJsonPath}"
            );
        }

        if (!Directory.Exists(nodeModulesPath))
        {
            throw new InvalidOperationException(
                "H2PHONE.Web chưa cài thư viện.\n\n" +
                $"Mở Terminal tại:\n{webDirectory}\n\n" +
                "Sau đó chạy:\nyarn install"
            );
        }

        ProcessStartInfo startInfo = new()
        {
            FileName = "yarn.cmd",
            WorkingDirectory = webDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Tương đương:
        // yarn dev --host 127.0.0.1 --port 5173 --strictPort
        startInfo.ArgumentList.Add("dev");
        startInfo.ArgumentList.Add("--host");
        startInfo.ArgumentList.Add("127.0.0.1");
        startInfo.ArgumentList.Add("--port");
        startInfo.ArgumentList.Add("5173");
        startInfo.ArgumentList.Add("--strictPort");

        _webProcess = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        _webProcess.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Debug.WriteLine(
                    $"[H2PHONE WEB] {args.Data}"
                );
            }
        };

        _webProcess.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                Debug.WriteLine(
                    $"[H2PHONE WEB ERROR] {args.Data}"
                );
            }
        };

        try
        {
            if (!_webProcess.Start())
            {
                throw new InvalidOperationException(
                    "Không thể khởi động H2PHONE.Web."
                );
            }
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Không thể chạy lệnh yarn.\n\n" +
                "Hãy kiểm tra Node.js và Yarn đã được cài chưa.\n\n" +
                "Thử chạy trong Terminal:\n" +
                "yarn --version",
                exception
            );
        }

        _isOwnedProcess = true;

        _webProcess.BeginOutputReadLine();
        _webProcess.BeginErrorReadLine();

        await WaitForWebAsync(cancellationToken);
    }

    private static string GetSolutionRoot()
    {
        /*
         * AppContext.BaseDirectory:
         * H2PHONE.Desktop/bin/Debug/net8.0-windows/
         *
         * Đi lên 4 cấp để về thư mục solution.
         */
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

    private async Task WaitForWebAsync(
        CancellationToken cancellationToken)
    {
        DateTime timeoutAt = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < timeoutAt)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await IsWebReadyAsync(cancellationToken))
            {
                return;
            }

            if (_webProcess?.HasExited == true)
            {
                throw new InvalidOperationException(
                    $"H2PHONE.Web đã dừng với mã lỗi " +
                    $"{_webProcess.ExitCode}."
                );
            }

            await Task.Delay(
                300,
                cancellationToken
            );
        }

        throw new TimeoutException(
            "H2PHONE.Web không khởi động trong vòng 30 giây."
        );
    }

    private async Task<bool> IsWebReadyAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response =
                await _httpClient.GetAsync(
                    WebUrl,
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
            _webProcess is null ||
            _webProcess.HasExited)
        {
            return;
        }

        try
        {
            // Tắt yarn và Vite được tạo ra bởi yarn.
            _webProcess.Kill(
                entireProcessTree: true
            );

            _webProcess.WaitForExit(3000);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"Không thể dừng H2PHONE.Web: " +
                $"{exception.Message}"
            );
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this
        );
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        Stop();

        _webProcess?.Dispose();
        _httpClient.Dispose();
    }
}