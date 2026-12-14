using Accessibility;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Diagnostics;
using System.Globalization;

namespace AetherDesktop.Windows.Shell;

public sealed record TrayIcon(nint Toolbar, int Child, string Label, ImageSource? Icon)
{
    public string Caption => Label.Split(new[] { '\r', '\n' }, 2)[0].Trim();
    public bool Initial => Symbol[0] < 0xE000 || Symbol[0] > 0xF8FF;
    public string Symbol
    {
        get
        {
            var title = Label.ToUpperInvariant();
            if (title.Contains("REDE") || title.Contains("NETWORK") || title.Contains("WI-FI")) return "\uE701";
            if (title.Contains("ALTO-FAL") || title.Contains("VOLUME") || title.Contains("SPEAKERS")) return "\uE767";
            if (title.Contains("BATERIA") || title.Contains("BATTERY")) return "\uE83F";
            if (title.Contains("BLUETOOTH")) return "\uE702";
            if (title.Contains("SEGURANÇA") || title.Contains("SECURITY") || title.Contains("AÇÕES NECESSÁRIAS")) return "\uEA18";
            if (title.Contains("CPU") || title.Contains("MEMÓRIA")) return "\uE950";
            if (title.Contains("GRÁFICOS") || title.Contains("GRAPHICS")) return "\uE7F4";
            if (title.Contains("TOUCHPAD") || title.Contains("SYNAPTICS")) return "\uE962";
            if (title.Contains("XBOX")) return "\uE7FC";
            if (title.Contains("VANGUARD")) return "\uEA18";
            if (title.Contains("DEFINIÇ") || title.Contains("SETTINGS")) return "\uE713";
            if (title.Contains("ASSISTENTE") || title.Contains("ASSISTANT")) return "\uE897";
            return string.IsNullOrEmpty(Caption) ? "?" : StringInfo.GetNextTextElement(Caption);
        }
    }
}

// The Explorer toolbar hierarchy is Windows 10 specific. Never keep COM objects or icon images on disk.
public static class NotificationArea
{
    private static readonly SemaphoreSlim Gate = new(1);
    private static IEnumerable<nint> Toolbars()
    {
        var shell = GetShellWindow();
        if (shell == 0 || GetWindowThreadProcessId(shell, out var pid) == 0) yield break;
        foreach (var path in new[] { "NotifyIconOverflowWindow/ToolbarWindow32",
            "Shell_TrayWnd/TrayNotifyWnd/SysPager/ToolbarWindow32", "Shell_TrayWnd/TrayNotifyWnd/ToolbarWindow32" })
        {
            nint window = 0;
            foreach (var part in path.Split('/'))
            {
                window = FindWindowExW(window, 0, part, null);
                if (window == 0) break;
            }
            if (window != 0 && GetWindowThreadProcessId(window, out var owner) != 0 && owner == pid)
                yield return window;
        }
    }

    public static async Task<IReadOnlyList<TrayIcon>> ReadAsync(CancellationToken token)
    {
        if (!await Gate.WaitAsync(400, token)) return [];
        return await Task.Run(() =>
        {
            var result = new List<TrayIcon>();
            try
            {
                foreach (var window in Toolbars())
                {
                    token.ThrowIfCancellationRequested();
                    try { Inspect(window, result, null, false); }
                    catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException) { }
                }
                ResolveArt(result, token);
                return result;
            }
            finally { Gate.Release(); }
        });
    }

    public static Task<bool> OpenAsync(TrayIcon item, bool context) => Task.Run(() =>
    {
        try { return Toolbars().Contains(item.Toolbar) && Inspect(item.Toolbar, null, item, context); }
        catch (Exception) { return false; }
    });

    private static bool Inspect(nint hwnd, List<TrayIcon>? items, TrayIcon? requested, bool context)
    {
        var id = typeof(IAccessible).GUID;
        if (!GetWindowRect(hwnd, out var rect) ||
            AccessibleObjectFromWindow(hwnd, 0xFFFFFFFC, ref id, out var view) != 0 || view == null) return false;
        try
        {
            var count = Math.Min(256, view.accChildCount);
            if (count == 0) return false;
            int width = rect.Right - rect.Left, height = rect.Bottom - rect.Top;

            for (int i = 1; i <= count; i++)
            {
                if (requested != null && requested.Child != i) continue;
                try
                {
                    if ((Convert.ToInt32(view.get_accState(i)) & 0x8001) != 0) continue;
                    var label = view.get_accName(i)?.Trim();
                    if (string.IsNullOrEmpty(label)) continue;
                    view.accLocation(out int x, out int y, out int w, out int h, i);
                    x -= rect.Left;
                    y -= rect.Top;
                    if (x < 0 || y < 0 || w < 8 || h < 8 || x + w > width || y + h > height) continue;
                    if (requested == null)
                    {
                        items!.Add(new(hwnd, i, label, null));
                        continue;
                    }
                    // Recheck the accessible identity after a tray update or Explorer restart.
                    if (label != requested.Label) return false;
                    var point = (nint)((x + w / 2) | ((y + h / 2) << 16));
                    if (!PostMessageW(hwnd, 0x0200, 0, point)) return false;
                    return context
                        ? PostMessageW(hwnd, 0x0204, 2, point) && PostMessageW(hwnd, 0x0205, 0, point)
                        : PostMessageW(hwnd, 0x0201, 1, point) && PostMessageW(hwnd, 0x0202, 0, point);
                }
                catch (COMException) { }
            }
            return false;
        }
        finally { if (Marshal.IsComObject(view)) Marshal.ReleaseComObject(view); }
    }

    // The native tooltip is the identity. Artwork is best effort and never used to route a click.
    private static readonly IconService Artwork = new();
    private static void ResolveArt(List<TrayIcon> icons, CancellationToken token)
    {
        if (icons.Count == 0) return;
        static string Key(string name) => new(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        var keys = icons.Select(e => Key(e.Label)).ToArray();
        using var current = Process.GetCurrentProcess();
        var apps = Process.GetProcesses();
        try
        {
            foreach (var app in apps)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var key = Key(app.ProcessName);
                    if (key.Length < 3 || !keys.Any(s => s.Contains(key, StringComparison.Ordinal))) continue;
                    if (app.SessionId != current.SessionId || app.MainModule?.FileName is not { } path ||
                        !Core.Models.AppIdentity.IsExecutable(path)) continue;
                    for (int i = 0; i < icons.Count; i++)
                    {
                        if (icons[i].Icon == null && keys[i].Contains(key, StringComparison.Ordinal))
                            icons[i] = icons[i] with { Icon = Artwork.Get(path) };
                    }
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException
                    or NotSupportedException or ArgumentException) { }
            }
        }
        finally { foreach (var app in apps) app.Dispose(); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("user32")] private static extern nint GetShellWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint handle, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindWindowExW(nint parent, nint last, string name, string? title);
    [DllImport("oleacc")] private static extern int AccessibleObjectFromWindow(nint handle, uint kind, ref Guid id,
        [MarshalAs(UnmanagedType.Interface)] out IAccessible? target);
    [DllImport("user32")] private static extern bool GetWindowRect(nint handle, out Bounds bounds);
    [DllImport("user32")] private static extern bool PostMessageW(nint handle, uint message, nint w, nint l);
}
