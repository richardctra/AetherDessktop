using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using AetherDesktop.Windows.Shell;
using Xunit;

namespace AetherDesktop.Integration.Tests;

// Only exercise our own temporary icon. The user's icons must never receive a test action.
internal static class TrayProbe
{
    public static async Task RunAsync(Window host)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(host).Handle)!;
        const int callback = 0x8000 + 341;
        string label = "AetherDesktop Test " + Guid.NewGuid().ToString("N");
        var data = new IconData
        {
            Size = Marshal.SizeOf<IconData>(), Handle = source.Handle, Id = 1, Flags = 7, Message = callback,
            Icon = LoadIconW(0, 32512), Tip = label
        };
        bool left = false, right = false;
        var callbacks = new List<int>();
        nint Hook(nint hwnd, int msg, nint w, nint l, ref bool handled)
        {
            if (msg == callback)
            {
                callbacks.Add((int)l);
                left |= (int)l is 0x202 or 0x203 or 0x400;
                right |= (int)l is 0x205 or 0x7B;
                handled = true;
            }
            return 0;
        }
        source.AddHook(Hook);
        try
        {
            Assert.True(Shell_NotifyIconW(0, ref data));
            var token = TestContext.Current.CancellationToken;
            await Task.Delay(1500, token);
            var icons = await NotificationArea.ReadAsync(token);
            var item = Assert.Single(icons, icon => icon.Label == label);
            var opened = await NotificationArea.OpenAsync(item, false);
            await Task.Delay(1000, token);
            var menu = await NotificationArea.OpenAsync(item, true);
            await Task.Delay(1000, token);
            Assert.True(opened && left && menu && right, $"Opened {opened}, left {left}, menu {menu}, right {right}, child {item.Child}, toolbar {item.Toolbar}, callbacks {string.Join(",", callbacks)}");
        }
        finally
        {
            Shell_NotifyIconW(2, ref data);
            source.RemoveHook(Hook);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct IconData
    {
        public int Size;
        public nint Handle;
        public int Id, Flags, Message;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string? Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string? Caption;
        public uint InfoFlags;
        public Guid Guid;
        public nint Balloon;
    }
    [DllImport("shell32", ExactSpelling = true)] private static extern bool Shell_NotifyIconW(int operation, ref IconData data);
    [DllImport("user32", ExactSpelling = true)] private static extern nint LoadIconW(nint module, nint id);
}
