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

        string distIndexPath = Path.Combine(
            webDirectory,
            "dist",
            "index.html"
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
                "Sau đó chạy:\nnpm install"
            );
        }

        (string nodePath, string npmCliPath) = GetNpmRuntime();

        await BuildWebAsync(
            webDirectory,
            nodePath,
            npmCliPath,
            cancellationToken
        );

        if (!File.Exists(distIndexPath))
        {
            throw new FileNotFoundException(
                $"Build Web hoàn tất nhưng không tìm thấy:\n{distIndexPath}"
            );
        }

        // Luôn build trước để một Vite Preview còn chạy từ phiên trước không
        // tiếp tục phục vụ bundle cũ. Preview đọc lại dist cho request mới.
        if (await IsWebReadyAsync(cancellationToken))
        {
            return;
        }

        ProcessStartInfo startInfo = new()
        {
            FileName = nodePath,
            WorkingDirectory = webDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Phục vụ nội dung đã tạo trong H2PHONE.Web/dist.
        // Tương đương: npm run preview -- --host 127.0.0.1 --port 5173 --strictPort
        startInfo.ArgumentList.Add(npmCliPath);
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("preview");
        startInfo.ArgumentList.Add("--");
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
                "Không thể chạy bản build H2PHONE.Web.\n\n" +
                "Hãy kiểm tra Node.js và npm đã được cài chưa.\n\n" +
                "Thử chạy trong Terminal:\n" +
                "npm --version",
                exception
            );
        }

        _isOwnedProcess = true;

        _webProcess.BeginOutputReadLine();
        _webProcess.BeginErrorReadLine();

        await WaitForWebAsync(cancellationToken);
    }

    private static async Task BuildWebAsync(
        string webDirectory,
        string nodePath,
        string npmCliPath,
        CancellationToken cancellationToken)
    {
        ProcessStartInfo buildStartInfo = new()
        {
            FileName = nodePath,
            WorkingDirectory = webDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Ghi đè .env của Web để REST API và SignalR luôn dùng đúng
        // địa chỉ HTTPS mà Desktop khởi động H2PHONE.Server.
        buildStartInfo.Environment["VITE_API_URL"] =
            ServerProcessService.ServerUrl;

        buildStartInfo.ArgumentList.Add(npmCliPath);
        buildStartInfo.ArgumentList.Add("run");
        buildStartInfo.ArgumentList.Add("build");

        using Process buildProcess = new()
        {
            StartInfo = buildStartInfo
        };

        try
        {
            if (!buildProcess.Start())
            {
                throw new InvalidOperationException(
                    "Không thể khởi động tiến trình build H2PHONE.Web."
                );
            }

            Task<string> standardOutputTask =
                buildProcess.StandardOutput.ReadToEndAsync(cancellationToken);

            Task<string> standardErrorTask =
                buildProcess.StandardError.ReadToEndAsync(cancellationToken);

            await buildProcess.WaitForExitAsync(cancellationToken);

            string standardOutput = await standardOutputTask;
            string standardError = await standardErrorTask;

            if (!string.IsNullOrWhiteSpace(standardOutput))
            {
                Debug.WriteLine($"[H2PHONE WEB BUILD] {standardOutput}");
            }

            if (buildProcess.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    "Build H2PHONE.Web thất bại.\n\n" +
                    standardError.Trim()
                );
            }

            if (!string.IsNullOrWhiteSpace(standardError))
            {
                Debug.WriteLine($"[H2PHONE WEB BUILD] {standardError}");
            }
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException &&
                  exception is not InvalidOperationException)
        {
            throw new InvalidOperationException(
                "Không thể chạy npm run build.\n\n" +
                "Hãy kiểm tra Node.js và npm đã được cài đặt.",
                exception
            );
        }
    }

    private static (string NodePath, string NpmCliPath) GetNpmRuntime()
    {
        string pathValue =
            Environment.GetEnvironmentVariable("PATH")
            ?? string.Empty;

        foreach (string pathEntry in pathValue.Split(
            Path.PathSeparator,
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries
        ))
        {
            if (pathEntry.Contains(
                "node_modules",
                StringComparison.OrdinalIgnoreCase
            ))
            {
                continue;
            }

            string nodePath = Path.Combine(pathEntry, "node.exe");
            string npmCliPath = Path.Combine(
                pathEntry,
                "node_modules",
                "npm",
                "bin",
                "npm-cli.js"
            );

            if (File.Exists(nodePath) && File.Exists(npmCliPath))
            {
                return (nodePath, npmCliPath);
            }
        }

        throw new FileNotFoundException(
            "Không tìm thấy Node.js/npm hợp lệ trong PATH.\n\n" +
            "Hãy cài lại Node.js rồi mở lại H2PHONE."
        );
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
            // Tắt npm và Vite Preview được tạo ra bởi npm.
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
