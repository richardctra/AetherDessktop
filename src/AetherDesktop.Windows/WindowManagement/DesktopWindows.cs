using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using Microsoft.Win32.SafeHandles;

namespace AetherDesktop.Windows.WindowManagement;

public sealed class DesktopWindows : IDesktopWindows
{
    private const int ExtendedStyle = -20;
    private const long ToolWindow = 0x80, AppWindow = 0x40000, NoActivate = 0x08000000;
    private const int Owner = 4, Cloaked = 14, Minimize = 6, Restore = 9;

    public static void ConfigureDock(nint handle)
    {
        long style = GetWindowLongPtrW(handle, ExtendedStyle);
        SetWindowLongPtrW(handle, ExtendedStyle, (nint)((style | ToolWindow | NoActivate) & ~AppWindow));
    }

    public DockLayout Defaults()
    {
        var system = Environment.SystemDirectory;
        string[] files = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            Path.Combine(system, "notepad.exe"), Path.Combine(system, "mspaint.exe")];
        return new(files.Where(CanPin));
    }

    public bool CanPin(string path)
    {
        if (!AppIdentity.IsExecutable(path) || DockLayout.Comparer.Equals(path, Environment.ProcessPath))
            return false;
        try
        {
            return new DriveInfo(path[..3]).DriveType == DriveType.Fixed
                && File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        { return false; }
    }

    public bool Launch(string path)
    {
        if (!CanPin(path)) return false;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(path)
            {
                WorkingDirectory = Path.GetDirectoryName(path)!,
                UseShellExecute = false
            });
            return process != null;
        }
        catch (Exception error) when (error is Win32Exception or IOException or InvalidOperationException
            or UnauthorizedAccessException) { return false; }
    }

    public bool Activate(RunningWindow window, bool toggle)
    {
        var handle = window.Handle;
        if (!IsWindowVisible(handle) || GetWindowThreadProcessId(handle, out var pid) == 0 ||
            pid != window.ProcessId || pid == Environment.ProcessId) return false;
        if (toggle && GetForegroundWindow() == handle && !IsIconic(handle))
            return ShowWindowAsync(handle, Minimize);
        bool minimized = IsIconic(handle);
        if (minimized && !ShowWindowAsync(handle, Restore)) return false;
        return SetForegroundWindow(handle) || GetForegroundWindow() == handle || minimized;
    }

    public IReadOnlyList<RunningWindow> Snapshot()
    {
        var windows = new List<RunningWindow>();
        var apps = new Dictionary<uint, AppIdentity>();
        var shell = GetShellWindow();
        var title = new StringBuilder(1024);
        var type = new StringBuilder(128);
        EnumWindows((handle, _) =>
        {
            if (handle == shell || !IsWindowVisible(handle) ||
                GetWindowThreadProcessId(handle, out var pid) == 0 || pid == Environment.ProcessId) return true;
            long style = GetWindowLongPtrW(handle, ExtendedStyle);
            if ((style & AppWindow) == 0 && ((style & (ToolWindow | NoActivate)) != 0
                || GetWindow(handle, Owner) != 0)) return true;
            if (DwmGetWindowAttribute(handle, Cloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;
            if (GetWindowTextW(handle, title, title.Capacity) <= 0) return true;
            GetClassNameW(handle, type, type.Capacity);
            string name = type.ToString();
            if (name is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Progman" or "WorkerW") return true;
            if (!apps.TryGetValue(pid, out var app))
                apps[pid] = app = ReadIdentity(pid);
            var text = title.ToString().Trim();
            if (text.Length == 0) return true;
            var explicitId = WindowIdentity.Read(handle);
            if (explicitId != null)
            {
                bool shared = name == "ApplicationFrameWindow" || app.Executable == null;
                app = new("aumid:" + explicitId, shared ? text : app.Name, shared ? null : app.Executable);
            }
            else if (name == "ApplicationFrameWindow" || app.Executable == null && app.Key.StartsWith("pid:"))
                app = new($"window:{pid}:{handle}", text, null);
            windows.Add(new(handle, pid, text, app, IsIconic(handle)));
            return true;
        }, 0);
        return windows;
    }

    private static AppIdentity ReadIdentity(uint pid)
    {
        using var process = OpenProcess(0x1000, false, pid);
        if (!process.IsInvalid)
        {
            var path = new StringBuilder(1024);
            int length = path.Capacity;
            if (QueryFullProcessImageNameW(process, 0, path, ref length))
            {
                var file = path.ToString();
                var id = new StringBuilder(256);
                int size = id.Capacity;
                if (GetApplicationUserModelId(process, ref size, id) == 0 && id.Length > 0)
                    return new("aumid:" + id, Path.GetFileNameWithoutExtension(file), null);
                if (AppIdentity.IsExecutable(file)) return AppIdentity.Desktop(file);
            }
        }
        return new("pid:" + pid, string.Empty, null);
    }

    private delegate bool EnumProc(nint window, nint data);
    [DllImport("user32")] private static extern bool EnumWindows(EnumProc callback, nint data);
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] private static extern nint GetWindow(nint window, int cmd);
    [DllImport("user32")] private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32")] private static extern nint SetWindowLongPtrW(nint window, int index, nint value);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetWindowTextW(nint window, StringBuilder value, int length);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassNameW(nint window, StringBuilder value, int length);
    [DllImport("kernel32")] private static extern SafeProcessHandle OpenProcess(int access, bool inherit, uint pid);
    [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, int flags, StringBuilder path, ref int size);
    [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetApplicationUserModelId(SafeProcessHandle process, ref int size, StringBuilder id);
    [DllImport("dwmapi")] private static extern int DwmGetWindowAttribute(nint window, int key, out int value, int size);
    [DllImport("user32")] private static extern bool IsIconic(nint window);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern bool ShowWindowAsync(nint window, int cmd);
    [DllImport("user32")] private static extern bool SetForegroundWindow(nint window);
}
