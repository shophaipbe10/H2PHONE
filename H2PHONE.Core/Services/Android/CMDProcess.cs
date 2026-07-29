using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Services.Android
{
    internal class CMDProcess
    {
        public static string ExecuteCommand(string argument, int timeout = 0)
        {
            string result;
            using (Process process = new Process())
            {
                process.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
                process.StartInfo.FileName = "cmd.exe";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;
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
                            result = CMDProcess.HandleOutput(process, autoResetEvent, autoResetEvent2, timeout, false);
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
                    process.StartInfo.WindowStyle = ProcessWindowStyle.Hidden;
                    process.StartInfo.FileName = "cmd.exe";
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.CreateNoWindow = true;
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
                    result = ((!string.IsNullOrEmpty(errorMessage) && !forceRegular) ? errorMessage : output.ToString().Trim());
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
    }
}
