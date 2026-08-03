using System.Diagnostics;
using H2PHONE.Core.Models.Audio;
using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.Android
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
            ADBService.CreateTempFolder(deviceId);
            string deviceFolder = AppStoragePathService.Default.GetPath(deviceId);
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

            process.Start();

            string standardOutput = process.StandardOutput.ReadToEnd();
            string standardError = process.StandardError.ReadToEnd();
            process.WaitForExit();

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

            return audioPath;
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

            string audioPath = await Task.Run(
                () => RecordDeviceAudio(deviceId, timeLimitSeconds, playAudioOnComputer),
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
