using System.Runtime.InteropServices;
using AetherDesktop.Core.Models;
using static AetherDesktop.Core.Models.ControlCenter;

namespace AetherDesktop.Windows.ControlCenter;

// Resolve the current default endpoint for each operation. Never cache an unplugged device.
public sealed class AudioService
{
    public OutputLevel? Read() => Access(null, null, null);
    public OutputLevel? SetVolume(int value, string device) => Access(value, null, device);
    public OutputLevel? SetMute(bool value, string device) => Access(null, value, device);

    private static OutputLevel? Access(int? volume, bool? mute, string? expected)
    {
        IEnumeratorMM? enumerator = null;
        IDevice? device = null;
        IVolume? endpoint = null;
        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true)!;
            enumerator = (IEnumeratorMM)Activator.CreateInstance(type)!;
            enumerator.GetDefaultAudioEndpoint(0, 0, out device);
            device.GetId(out var id);
            if (expected != null && expected != id) return null;
            var iid = typeof(IVolume).GUID;
            device.Activate(ref iid, 23, 0, out endpoint);
            if (volume.HasValue) endpoint.SetMasterVolumeLevelScalar(Scalar(volume.Value), 0);
            if (mute.HasValue) endpoint.SetMute(mute.Value, 0);
            endpoint.GetMasterVolumeLevelScalar(out var scalar);
            endpoint.GetMute(out var muted);
            return new(id, Percent(scalar), muted);
        }
        catch (Exception e) when (e is COMException or InvalidCastException or UnauthorizedAccessException
            or TypeLoadException or System.Reflection.TargetInvocationException) { return null; }
        finally
        {
            if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            if (device != null) Marshal.ReleaseComObject(device);
            if (enumerator != null) Marshal.ReleaseComObject(enumerator);
        }
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumeratorMM
    {
        void EnumAudioEndpoints(int flow, uint mask, out nint devices);
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        void Activate(ref Guid iid, uint context, nint parameters, out IVolume volume);
        void OpenPropertyStore(uint mode, out nint store);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IVolume
    {
        void RegisterControlChangeNotify(nint callback);
        void UnregisterControlChangeNotify(nint callback);
        void GetChannelCount(out uint count);
        void SetMasterVolumeLevel(float level, nint context);
        void SetMasterVolumeLevelScalar(float level, nint context);
        void GetMasterVolumeLevel(out float level);
        void GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel(uint channel, float level, nint context);
        void SetChannelVolumeLevelScalar(uint channel, float level, nint context);
        void GetChannelVolumeLevel(uint channel, out float level);
        void GetChannelVolumeLevelScalar(uint channel, out float level);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, nint context);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }
}
