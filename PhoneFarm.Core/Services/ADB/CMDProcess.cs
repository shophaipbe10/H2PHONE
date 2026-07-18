using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.ADB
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
                bool flag = timeout == 0;
                if (flag)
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
                    bool flag = timeout == -1;
                    if (flag)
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
                    bool flag2 = e.Data == null;
                    if (flag2)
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
                    bool flag2 = e.Data == null;
                    if (flag2)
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
                bool flag = p.WaitForExit(timeout) && outputWaitHandle.WaitOne(timeout) && errorWaitHandle.WaitOne(timeout);
                if (flag)
                {
                    string text = error.ToString().Trim();
                    result = ((!string.IsNullOrEmpty(text) && !forceRegular) ? text : output.ToString().Trim());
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
