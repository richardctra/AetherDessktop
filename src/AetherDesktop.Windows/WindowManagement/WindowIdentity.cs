using System.Runtime.InteropServices;

namespace AetherDesktop.Windows.WindowManagement;

internal static class WindowIdentity
{
    private static readonly Guid StoreId = typeof(IPropertyStore).GUID;
    private static readonly PropertyKey AppId = new()
    {
        Format = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
        Id = 5
    };

    public static string? Read(nint window)
    {
        IPropertyStore? store = null;
        PropVariant value = default;
        try
        {
            if (SHGetPropertyStoreForWindow(window, in StoreId, out store) < 0 || store == null ||
                store.GetValue(in AppId, out value) < 0 || value.Type != 31 || value.Pointer == 0)
                return null;
            var id = Marshal.PtrToStringUni(value.Pointer);
            return string.IsNullOrWhiteSpace(id) ? null : id;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or EntryPointNotFoundException)
        { return null; }
        finally
        {
            PropVariantClear(ref value);
            if (store != null) Marshal.ReleaseComObject(store);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey { public Guid Format; public uint Id; }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public nint Pointer;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(in PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(in PropertyKey key, in PropVariant value);
        [PreserveSig] int Commit();
    }

    [DllImport("shell32")] private static extern int SHGetPropertyStoreForWindow(nint hwnd,
        in Guid guid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);
    [DllImport("ole32")] private static extern int PropVariantClear(ref PropVariant value);
}
