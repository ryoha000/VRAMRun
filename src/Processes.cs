using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32.SafeHandles;

namespace VRAMRun;

internal record Entry(int Pid, long Created, string Path, ulong Bytes, bool CanEnd)
{
    public string Name => System.IO.Path.GetFileName(Path);
    public string Amount => Bytes < 1048576 ? "< 1" : $"{Bytes / 1048576d:N0}";
    public string Usage => $"{Amount} MiB";
    public string Detail => CanEnd ? $"PID  {Pid}" : $"PID  {Pid}  ·  保護されたプロセス";
    public ImageSource? Icon { get; init; }
    public (int Pid, long Created, string Path) Identity => (Pid, Created, Path);
    public string Summary => $"{Name}   PID {Pid}   {Usage}";
}

internal static class Processes
{
    internal const uint Query = 0x400, Terminate = 1, Synchronize = 0x100000;
    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "csrss.exe", "wininit.exe", "winlogon.exe", "services.exe", "lsass.exe",
        "smss.exe", "svchost.exe", "dwm.exe", "fontdrvhost.exe", "explorer.exe",
        "sihost.exe", "ShellExperienceHost.exe", "StartMenuExperienceHost.exe"
    };

    public static Entry? Describe(SafeProcessHandle handle, int pid, ulong bytes, int session)
    {
        var path = new StringBuilder(1024);
        int size = path.Capacity;
        if (!QueryFullProcessImageName(handle, 0, path, ref size) ||
            !GetProcessTimes(handle, out long created, out _, out _, out _)) return null;
        string file = path.ToString();
        bool canEnd = pid != Environment.ProcessId && !Protected.Contains(Path.GetFileName(file))
            && ProcessIdToSessionId(pid, out int targetSession) && targetSession == session && session > 0
            && IsProcessCritical(handle, out bool critical) && !critical;
        return new(pid, created, file, bytes, canEnd);
    }

    public static List<string> EndBatch(IEnumerable<Entry> targets)
    {
        List<string> failures = [];
        foreach (var entry in targets)
        {
            try { End(entry); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                failures.Add($"{entry.Name} (PID {entry.Pid})  {ex.Message}");
            }
        }
        return failures;
    }

    public static void End(Entry selected)
    {
        if (!selected.CanEnd) throw new InvalidOperationException("保護されたプロセスです。");
        using var handle = OpenProcess(Query | Terminate | Synchronize, false, selected.Pid);
        if (handle.IsInvalid) throw new Win32Exception();

        // Check and terminate through the same handle, even if the PID is reused.
        using var self = Process.GetCurrentProcess();
        var current = Describe(handle, selected.Pid, 0, self.SessionId);
        if (current is null || current.Identity != selected.Identity)
            throw new InvalidOperationException("対象のプロセスはすでに終了したか、変更されています。");
        if (!current.CanEnd) throw new InvalidOperationException("保護されたプロセスです。");
        if (!TerminateProcess(handle, 1)) throw new Win32Exception();
        if (WaitForSingleObject(handle, 3000) != 0)
            throw new InvalidOperationException("終了を確認できません。F5 で再確認してください。");
    }

    public static ImageSource? LoadIcon(string path)
    {
        if (ExtractIconEx(path, 0, out var icon, IntPtr.Zero, 1) != 1 || icon == IntPtr.Zero) return null;
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is ArgumentException or COMException) { return null; }
        finally { DestroyIcon(icon); }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, StringBuilder path, ref int size);
    [DllImport("kernel32.dll")]
    private static extern bool GetProcessTimes(SafeProcessHandle process, out long created, out long exit, out long kernel, out long user);
    [DllImport("kernel32.dll")]
    private static extern bool ProcessIdToSessionId(int pid, out int session);
    [DllImport("kernel32.dll")]
    private static extern bool IsProcessCritical(SafeProcessHandle process, out bool critical);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(SafeProcessHandle process, uint exitCode);
    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out IntPtr large, IntPtr small, uint count);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);
}
