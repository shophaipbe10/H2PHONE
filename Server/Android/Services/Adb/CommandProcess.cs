using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Services.Adb
{
    internal readonly record struct CommandProcessResult(
        int ExitCode,
        string Output,
        string Error,
        bool TimedOut
    );

    internal class CommandProcess
    {
        public static string ExecuteCommand(string argument, int timeout = 0)
        {
            string result;
            using (Process process = new Process())
            {
                process.StartInfo = CreateProcessStartInfo("cmd.exe");
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.StandardOutputEncoding = Encoding.UTF8;
                process.StartInfo.Arguments = argument;
                if (timeout == 0)
                {
                    process.Start();
                    StringBuilder stringBuilder = new StringBuilder();
                    try
                    {
                        while (!process.StandardOutput.EndOfStream)
                        {
                            stringBuilder.Append(process.StandardOutput.ReadLine());
                            stringBuilder.Append(Environment.NewLine);
                        }
                        process.WaitForExit();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex.Message);
                    }
                    result = stringBuilder.ToString();
                }
                else
                {
                    using (AutoResetEvent autoResetEvent = new AutoResetEvent(false))
                    {
                        using (AutoResetEvent autoResetEvent2 = new AutoResetEvent(false))
                        {
                            result = CommandProcess.HandleOutput(process, autoResetEvent, autoResetEvent2, timeout, false);
                        }
                    }
                }
            }
            return result;
        }

        public static void ExecuteCommandNoReturn(string argument, int timeout = 1000)
        {
            using (Process process = new Process())
            {
                try
                {
                    process.StartInfo = CreateProcessStartInfo("cmd.exe");
                    process.StartInfo.Arguments = argument;
                    process.Start();
                    if (timeout == -1)
                    {
                        process.WaitForExit();
                    }
                    else
                    {
                        process.WaitForExit(timeout);
                    }
                }
                catch
                {
                }
            }
        }

        private static string HandleOutput(Process p, AutoResetEvent outputWaitHandle, AutoResetEvent errorWaitHandle, int timeout, bool forceRegular)
        {
            StringBuilder output = new StringBuilder();
            StringBuilder error = new StringBuilder();
            string result;
            try
            {
                p.OutputDataReceived += delegate (object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        try
                        {
                            outputWaitHandle.Set();
                            return;
                        }
                        catch
                        {
                            return;
                        }
                    }
                    try
                    {
                        output.AppendLine(e.Data);
                    }
                    catch
                    {
                    }
                };
                p.ErrorDataReceived += delegate (object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        try
                        {
                            errorWaitHandle.Set();
                            return;
                        }
                        catch
                        {
                            return;
                        }
                    }
                    try
                    {
                        error.AppendLine(e.Data);
                    }
                    catch
                    {
                    }
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (p.WaitForExit(timeout) && outputWaitHandle.WaitOne(timeout) && errorWaitHandle.WaitOne(timeout))
                {
                    string errorMessage = error.ToString().Trim();
                    result = !string.IsNullOrEmpty(errorMessage) && !forceRegular ? errorMessage : output.ToString().Trim();
                }
                else
                {
                    result = "PROCESS TIMEOUT";
                }
            }
            catch (Exception ex)
            {
                result = ex.Message;
            }
            return result;
        }

        private static ProcessStartInfo CreateProcessStartInfo(string fileName)
        {
            return new ProcessStartInfo
            {
                WindowStyle = ProcessWindowStyle.Hidden,
                FileName = fileName,
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }

        internal static Task<CommandProcessResult> ExecuteAsync(
            string fileName,
            IEnumerable<string> arguments,
            int timeoutMilliseconds = 0,
            string? workingDirectory = null,
            CancellationToken cancellationToken = default
        )
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
            ArgumentNullException.ThrowIfNull(arguments);

            ProcessStartInfo startInfo = CreateProcessStartInfo(fileName);
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;

            string? resolvedWorkingDirectory = workingDirectory;
            if (string.IsNullOrWhiteSpace(resolvedWorkingDirectory))
            {
                resolvedWorkingDirectory = Path.GetDirectoryName(fileName);
            }
            if (!string.IsNullOrWhiteSpace(resolvedWorkingDirectory))
            {
                startInfo.WorkingDirectory = resolvedWorkingDirectory;
            }

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            return ExecuteAsync(startInfo, timeoutMilliseconds, cancellationToken);
        }

        private static async Task<CommandProcessResult> ExecuteAsync(
            ProcessStartInfo startInfo,
            int timeoutMilliseconds,
            CancellationToken cancellationToken
        )
        {
            if (timeoutMilliseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds));
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                using CancellationTokenSource? timeoutSource = timeoutMilliseconds > 0
                    ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)
                    : null;
                timeoutSource?.CancelAfter(timeoutMilliseconds);
                CancellationToken waitToken = timeoutSource?.Token ?? cancellationToken;

                try
                {
                    await process.WaitForExitAsync(waitToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    TryKillProcessTree(process);

                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }

                    return new CommandProcessResult(
                        -1,
                        GetCompletedResult(outputTask),
                        GetCompletedResult(errorTask),
                        TimedOut: true
                    );
                }

                await Task.WhenAll(outputTask, errorTask).ConfigureAwait(false);
                return new CommandProcessResult(
                    process.ExitCode,
                    outputTask.Result,
                    errorTask.Result,
                    TimedOut: false
                );
            }
        }

        private static void TryKillProcessTree(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
            }
        }

        private static string GetCompletedResult(Task<string> task)
        {
            return task.Status == TaskStatus.RanToCompletion
                ? task.Result
                : string.Empty;
        }
    }
}
