using System.Diagnostics;
using H2.Server.Android.Models.Audio;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.Adb
{
    public static class ScrcpyService
    {
        private const int DefaultAudioTimeLimitSeconds = 10;

        private static string GetScrcpyPath()
        {
            string scrcpyPath = AppStoragePathService.Default.GetPath(
                "Resources",
                "scrcpy",
                "scrcpy.exe"
            );

            if (!File.Exists(scrcpyPath))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy scrcpy.exe tại: " + scrcpyPath,
                    scrcpyPath
                );
            }

            return scrcpyPath;
        }

        public static void OpenDeviceScreen(
            string deviceId,
            IEnumerable<string>? options = null
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new ArgumentException("Thiếu deviceId.", nameof(deviceId));
            }

            string scrcpyPath = GetScrcpyPath();
            var startInfo = new ProcessStartInfo
            {
                FileName = scrcpyPath,
                WorkingDirectory = Path.GetDirectoryName(scrcpyPath)!,
                UseShellExecute = false
            };

            startInfo.ArgumentList.Add("-s");
            startInfo.ArgumentList.Add(deviceId);

            if (options != null)
            {
                foreach (string option in options.Where(value => !string.IsNullOrWhiteSpace(value)))
                {
                    startInfo.ArgumentList.Add(option);
                }
            }

            Process.Start(startInfo);
        }

        public static string RecordDeviceAudio(
            string deviceId,
            int timeLimitSeconds = DefaultAudioTimeLimitSeconds,
            bool playAudioOnComputer = false
        )
        {
            return RecordDeviceAudioAsync(
                deviceId,
                timeLimitSeconds,
                playAudioOnComputer
            ).GetAwaiter().GetResult();
        }

        public static async Task<string> RecordDeviceAudioAsync(
            string deviceId,
            int timeLimitSeconds = DefaultAudioTimeLimitSeconds,
            bool playAudioOnComputer = false,
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new ArgumentException("Thiếu deviceId.", nameof(deviceId));
            }

            if (deviceId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                deviceId is "." or "..")
            {
                throw new ArgumentException("DeviceId không hợp lệ.", nameof(deviceId));
            }

            if (timeLimitSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeLimitSeconds),
                    "Thời gian ghi âm phải lớn hơn 0 giây."
                );
            }

            string scrcpyPath = GetScrcpyPath();
            AdbService.CreateTempFolder(deviceId);
            string deviceFolder = AppStoragePathService.Default.GetDevicePath(deviceId);
            string audioPath = Path.Combine(deviceFolder, "phone-audio.wav");


            using Process process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = scrcpyPath,
                    WorkingDirectory = Path.GetDirectoryName(scrcpyPath)!,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            process.StartInfo.ArgumentList.Add("-s");
            process.StartInfo.ArgumentList.Add(deviceId);
            process.StartInfo.ArgumentList.Add("--audio-source=output");
            process.StartInfo.ArgumentList.Add("--no-video");
            process.StartInfo.ArgumentList.Add("--no-window");
            if (!playAudioOnComputer)
            {
                process.StartInfo.ArgumentList.Add("--no-playback");
            }
            process.StartInfo.ArgumentList.Add("--require-audio");
            process.StartInfo.ArgumentList.Add("--audio-codec=raw");
            process.StartInfo.ArgumentList.Add($"--record={audioPath}");
            process.StartInfo.ArgumentList.Add("--record-format=wav");
            process.StartInfo.ArgumentList.Add($"--time-limit={timeLimitSeconds}");

            if (!process.Start())
            {
                throw new InvalidOperationException(
                    $"Không thể khởi động scrcpy để ghi âm thiết bị {deviceId}."
                );
            }

            Task<string> standardOutputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> standardErrorTask = process.StandardError.ReadToEndAsync();
            using CancellationTokenSource timeoutSource =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            // scrcpy records for exactly timeLimitSeconds. The short grace period
            // only lets it finalize the WAV header and exit cleanly.
            timeoutSource.CancelAfter(TimeSpan.FromSeconds(timeLimitSeconds + 3));

            try
            {
                await process.WaitForExitAsync(timeoutSource.Token);
            }
            catch (OperationCanceledException)
            {
                TryKillProcessTree(process);
                try
                {
                    await Task.WhenAll(
                        standardOutputTask,
                        standardErrorTask
                    ).WaitAsync(TimeSpan.FromSeconds(3));
                }
                catch
                {
                    // Không để việc thu nốt log giữ node lại sau khi process đã bị dừng.
                }

                cancellationToken.ThrowIfCancellationRequested();
                throw new TimeoutException(
                    $"Ghi âm CAPTCHA trên thiết bị {deviceId} quá thời gian cho phép."
                );
            }

            string standardOutput = await standardOutputTask;
            string standardError = await standardErrorTask;

            if (process.ExitCode != 0)
            {
                string error = string.IsNullOrWhiteSpace(standardError)
                    ? standardOutput
                    : standardError;

                throw new InvalidOperationException(
                    $"Không thể ghi âm thiết bị {deviceId}. {error.Trim()}"
                );
            }

            if (!File.Exists(audioPath))
            {
                throw new IOException("Scrcpy không tạo file âm thanh: " + audioPath);
            }

            WavVolumeService.AmplifyQuietRecording(audioPath);
            return audioPath;
        }

        private static void TryKillProcessTree(Process process)
        {
            if (process.HasExited)
            {
                return;
            }

            try
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(3000);
            }
            catch
            {
                // Process có thể đã tự thoát trong lúc thực hiện lệnh dừng.
            }
        }

        public static async Task<AudioTranscription> RecordAndTranscribeEnglishAsync(
            string deviceId,
            WhisperTranscriptionService transcriptionService,
            int timeLimitSeconds = DefaultAudioTimeLimitSeconds,
            bool playAudioOnComputer = false,
            CancellationToken cancellationToken = default
        )
        {
            ArgumentNullException.ThrowIfNull(transcriptionService);

            cancellationToken.ThrowIfCancellationRequested();

            string audioPath = await RecordDeviceAudioAsync(
                deviceId,
                timeLimitSeconds,
                playAudioOnComputer,
                cancellationToken
            );

            cancellationToken.ThrowIfCancellationRequested();

            string transcriptionText = await transcriptionService.TranscribeEnglishAsync(
                audioPath,
                cancellationToken
            );

            return new AudioTranscription
            {
                AudioPath = audioPath,
                Text = transcriptionText?.Trim() ?? string.Empty,
                TimeLimitSeconds = timeLimitSeconds
            };
        }

        public static async Task<AudioTranscription> RecordAndTranscribeEnglishAsync(
            string deviceId,
            int timeLimitSeconds = DefaultAudioTimeLimitSeconds,
            bool playAudioOnComputer = false,
            CancellationToken cancellationToken = default
        )
        {
            using WhisperTranscriptionService transcriptionService = new();

            return await RecordAndTranscribeEnglishAsync(
                deviceId,
                transcriptionService,
                timeLimitSeconds,
                playAudioOnComputer,
                cancellationToken
            );
        }
    }
}
