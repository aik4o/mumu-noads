using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            return RunScript(args);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        finally
        {
            if (args.Length == 0 && !Console.IsInputRedirected)
            {
                Console.WriteLine("按任意键关闭窗口。");
                Console.ReadKey(true);
            }
        }
    }

    internal static int RunScript(string[] args, Action<string> writeLog = null)
    {
        string folder = Path.Combine(Path.GetTempPath(), "MuMu-NoAds-" + Guid.NewGuid().ToString("N"));
        string script = Path.Combine(folder, "MuMu-NoAds.ps1");
        Directory.CreateDirectory(folder);

        try
        {
            using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("MuMuNoAds.Script"))
            using (FileStream file = new FileStream(script, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                resource.CopyTo(file);
            }

            var start = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoLogo -NoProfile -ExecutionPolicy Bypass -File " + QuoteArgument(script) +
                    (args.Length == 0 ? " apply" : " " + string.Join(" ", args.Select(QuoteArgument))),
                UseShellExecute = false
            };
            start.EnvironmentVariables["MUMU_NOADS_ENTRY_POINT"] = "exe";
            if (writeLog != null)
            {
                start.CreateNoWindow = true;
                start.RedirectStandardOutput = true;
                start.RedirectStandardError = true;
                start.StandardOutputEncoding = Encoding.UTF8;
                start.StandardErrorEncoding = Encoding.UTF8;
                start.EnvironmentVariables["MUMU_NOADS_UTF8"] = "1";
            }

            using (Process child = Process.Start(start))
            {
                if (writeLog != null)
                {
                    DataReceivedEventHandler forward = (sender, line) =>
                    {
                        if (line.Data != null) { writeLog(line.Data); }
                    };
                    child.OutputDataReceived += forward;
                    child.ErrorDataReceived += forward;
                    child.BeginOutputReadLine();
                    child.BeginErrorReadLine();
                }
                child.WaitForExit();
                return child.ExitCode;
            }
        }
        finally
        {
            File.Delete(script);
            Directory.Delete(folder);
        }
    }

    private static string QuoteArgument(string value)
    {
        // Escape quotes and the backslashes before them or the closing quote.
        return "\"" + Regex.Replace(value, @"(\\*)(""|$)", match =>
        {
            string backslashes = match.Groups[1].Value;
            return backslashes + backslashes + (match.Groups[2].Length == 0 ? "" : "\\\"");
        }) + "\"";
    }
}
