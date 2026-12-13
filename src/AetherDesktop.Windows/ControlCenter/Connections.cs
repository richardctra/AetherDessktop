using AetherDesktop.Core.Models;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;
using Windows.System;
using static AetherDesktop.Core.Models.ControlCenter;

namespace AetherDesktop.Windows.ControlCenter;

public sealed class Connections
{
    public Connectivity Network()
    {
        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile();
            return profile?.GetNetworkConnectivityLevel() switch
            {
                NetworkConnectivityLevel.InternetAccess => Connectivity.Internet,
                NetworkConnectivityLevel.ConstrainedInternetAccess => Connectivity.Limited,
                NetworkConnectivityLevel.LocalAccess => Connectivity.Local,
                _ => Connectivity.Offline
            };
        }
        catch (Exception) { return Connectivity.Unknown; }
    }

    public async Task<RadioLevels> ReadAsync(CancellationToken token)
    {
        try
        {
            var radios = await Radio.GetRadiosAsync().AsTask(token);
            bool? State(RadioKind kind) => radios.Where(r => r.Kind == kind).ToArray() switch
            {
                [{ State: RadioState.On }] => true,
                [{ State: RadioState.Off }] => false,
                _ => null
            };
            return new(State(RadioKind.WiFi), State(RadioKind.Bluetooth));
        }
        catch (Exception) { return new(null, null); }
    }

    // Permission requests must originate on the UI thread and follow a deliberate user action.
    public async Task<bool> SwitchAsync(SettingsPage page, bool enabled, CancellationToken token)
    {
        if (page is not (SettingsPage.Wifi or SettingsPage.Bluetooth)) return false;
        try
        {
            if (await Radio.RequestAccessAsync().AsTask(token) != RadioAccessStatus.Allowed) return false;
            var radios = await Radio.GetRadiosAsync().AsTask(token);
            var kind = page == SettingsPage.Wifi ? RadioKind.WiFi : RadioKind.Bluetooth;
            var found = radios.SingleOrDefault(r => r.Kind == kind);
            if (found == null || found.State is not (RadioState.On or RadioState.Off)) return false;
            var desired = enabled ? RadioState.On : RadioState.Off;
            if (found.State == desired) return true;
            token.ThrowIfCancellationRequested();
            if (await found.SetStateAsync(desired).AsTask(token) != RadioAccessStatus.Allowed) return false;
            for (int i = 0; i < 12 && found.State != desired; i++) await Task.Delay(125, token);
            return found.State == desired;
        }
        catch (Exception) { return false; }
    }

    public async Task<bool> OpenAsync(SettingsPage page)
    {
        try
        {
            if (await Launcher.LaunchUriAsync(new Uri(Address(page)))) return true;
            if (page == SettingsPage.Wifi) return await Launcher.LaunchUriAsync(new Uri(Address(SettingsPage.Network)));
        }
        catch (Exception) { }
        return false;
    }
}

public sealed class AudioDeviceService
{
    public async Task<string> OutputAsync(CancellationToken token)
    {
        try
        {
            var id = MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default);
            return (await DeviceInformation.CreateFromIdAsync(id).AsTask(token))?.Name ?? "";
        }
        catch (Exception) { return ""; }
    }
}
