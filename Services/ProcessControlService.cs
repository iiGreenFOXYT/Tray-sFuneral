using System.Diagnostics;

namespace TraysFuneral.Services;

public class ProcessControlService
{
    public void KillProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            process.WaitForExit(5000);
        }
        catch
        {
        }
    }

    public void StartProcess(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath)) return;

        try
        {
            var info = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true
            };
            Process.Start(info);
        }
        catch
        {
        }
    }

    public void RestartProcess(int pid, string exePath)
    {
        KillProcess(pid);
        Thread.Sleep(500);
        StartProcess(exePath);
    }
}
