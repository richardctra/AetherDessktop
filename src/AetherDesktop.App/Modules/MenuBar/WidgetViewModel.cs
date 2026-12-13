using System.Globalization;
using System.Windows;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.Monitoring;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherDesktop.App.Modules.MenuBar;

public sealed record Detail(string Label, string Value);

public sealed partial class WidgetViewModel(WidgetOption option, MenuBarViewModel owner) : ObservableObject
{
    public WidgetKind Kind => option.Kind;
    public bool IsClock => Kind == WidgetKind.Clock;
    public bool IsMedia => Kind == WidgetKind.Media;
    public string Icon => Kind switch
    {
        WidgetKind.Cpu => "\uE950", WidgetKind.Gpu => "\uE7F4", WidgetKind.Ram => "\uECAA",
        WidgetKind.Network => "\uE839", WidgetKind.Battery => "\uE83F", WidgetKind.Thermal => "\uE9CA",
        WidgetKind.Media => "\uE8D6", _ => "\uE787"
    };

    internal object? Sample { get; set; }
    [ObservableProperty] private bool enabled = option.Enabled;
    [ObservableProperty] private string label = "";
    [ObservableProperty] private string summary = "";
    [ObservableProperty] private string note = "";
    [ObservableProperty] private string language = "pt-BR";
    [ObservableProperty] private string transportIcon = "";
    [ObservableProperty] private string transportLabel = "";
    [ObservableProperty] private Playback? playback;
    [ObservableProperty] private bool rejected;
    [ObservableProperty] private bool canMoveUp;
    [ObservableProperty] private bool canMoveDown;
    [ObservableProperty] private Detail[] rows = [];

    partial void OnEnabledChanged(bool value) => owner.Changed();
    [RelayCommand] private void Up() => owner.Move(this, -1);
    [RelayCommand] private void Down() => owner.Move(this, 1);
    [RelayCommand] private async Task TransportAsync(TransportAction action) =>
        Rejected = !await owner.SendAsync(action);

    private static string Text(string key) => (string)Application.Current.FindResource(key);
    internal void Format(bool english, bool sensors, ThermalReading? heat)
    {
        Language = english ? "en-US" : "pt-BR";
        var culture = CultureInfo.GetCultureInfo(Language);
        Label = Text("Widget" + Kind);
        CanMoveUp = owner.Items[0] != this;
        CanMoveDown = owner.Items[^1] != this;
        var unknown = Text("NoReading");
        string Number(double value, string format = "0") => value.ToString(format, culture);
        string Percent(double? value) => value.HasValue ? Number(value.Value) + "%" : "—";
        string Bytes(double? value) => value is not { } n ? unknown : n >= 1073741824
            ? Number(n / 1073741824, "0.00") + " GiB" : Number(n / 1048576, "0.0") + " MiB";
        string Rate(double? b) => b is not { } n ? "—" : n >= 1048576
            ? Number(n / 1048576, "0.0") + " MiB/s" : Number(n / 1024, "0.0") + " KiB/s";
        string Temp(double? value) => !sensors ? Text("SensorsOff") : value.HasValue ? Number(value.Value) + " °C" : unknown;
        string GpuTemp() => sensors && heat?.GpuSleeping == true ? Text("GpuAsleep") : Temp(heat?.Gpu);
        List<Detail> details = [];
        void Add(string key, string value) => details.Add(new(Text(key), value == "—" ? unknown : value));
        var note = "";
        var summary = "—";
        switch (Kind)
        {
            case WidgetKind.Cpu:
                var cpu = Sample as CpuReading;
                summary = "CPU " + Percent(cpu?.Percent);
                Add("Usage", Percent(cpu?.Percent));
                Add("Frequency", cpu?.Mhz is double mhz ? Number(mhz) + " MHz" : unknown);
                Add("TempLabel", Temp(heat?.Cpu));
                note = sensors && heat?.Cpu == null ? Text("CpuSensorHint") : Text("CpuHint");
                break;
            case WidgetKind.Gpu:
                var gpu = Sample as GraphicsReading;
                summary = "GPU " + Percent(gpu?.Percent);
                Add("Usage", Percent(gpu?.Percent));
                Add("Dedicated", Bytes(gpu?.Dedicated));
                if (gpu?.Device == null) Add("SharedMemory", Bytes(gpu?.Shared));
                else Add("Capacity", Bytes(gpu.Capacity));
                Add("TempLabel", GpuTemp());
                note = gpu?.Device ?? Text("GpuHint");
                break;
            case WidgetKind.Ram:
                var ram = Sample as RamReading;
                summary = "RAM " + Percent(ram == null ? null : 100d * (ram.Total - ram.Available) / ram.Total);
                Add("Used", Bytes(ram?.Total - ram?.Available));
                Add("FreeRam", Bytes(ram?.Available));
                Add("Capacity", Bytes(ram?.Total));
                break;
            case WidgetKind.Thermal:
                var hottest = heat?.Zones.MaxBy(zone => zone.Celsius);
                summary = heat?.Cpu != null ? "CPU " + Temp(heat.Cpu) :
                    hottest != null ? Text("ZoneLabel") + " " + Temp(hottest.Celsius) :
                    heat?.Gpu != null ? "GPU " + Temp(heat.Gpu) : heat?.GpuSleeping == true ? Text("GpuAsleep") : unknown;
                if (heat != null)
                    foreach (var zone in heat.Zones)
                        details.Add(new(Text("ZoneLabel") + " " + zone.Name, Temp(zone.Celsius)));
                Add("SensorCpu", Temp(heat?.Cpu));
                Add("SensorGpu", GpuTemp());
                note = hottest != null ? Text("ZoneHint") : Text("SensorHint");
                if (heat?.Cpu == null) note += " " + Text("CpuSensorHint");
                break;
            case WidgetKind.Network:
                var net = Sample as NetworkReading;
                summary = net?.Links == 0 ? Text("OfflineLabel") : "↓ " + Rate(net?.Down);
                Add("ActiveLinks", net?.Links.ToString(culture) ?? unknown);
                Add("Download", Rate(net?.Down));
                Add("Upload", Rate(net?.Up));
                note = Text("NetworkNote");
                break;
            case WidgetKind.Battery:
                var power = Sample as PowerReading;
                summary = power?.Present == false ? power.PluggedIn == true ? Text("AcOnly") : "—" : Percent(power?.Percent);
                Add("PowerSource", power?.PluggedIn == null ? unknown : Text(power.PluggedIn.Value ? "Outlet" : "WidgetBattery"));
                if (power?.Present == false) note = Text("NoBattery");
                else
                {
                    Add("Level", Percent(power?.Percent));
                    Add("Charging", power?.Charging == null ? unknown : Text(power.Charging.Value ? "YesText" : "NoText"));
                }
                break;
            case WidgetKind.Clock:
                var now = DateTime.Now;
                summary = now.ToString(english ? "ddd, MMM d   h:mm tt" : "ddd, d MMM   HH:mm", culture);
                note = now.ToString("D", culture);
                break;
            case WidgetKind.Media:
                if (Playback != Sample as Playback) Rejected = false;
                Playback = Sample as Playback;
                var playing = Playback?.Playing == true;
                TransportIcon = playing ? "\uE769" : "\uE768";
                TransportLabel = Text(playing ? "PauseTrack" : "PlayTrack");
                summary = string.IsNullOrWhiteSpace(Playback?.Title) ? Label : Playback.Title;
                note = Playback == null ? Text("NoSession") : Text(playing ? "PlayingLabel" : "PausedLabel");
                break;
        }
        Summary = summary;
        Note = note;
        if (!Rows.SequenceEqual(details)) Rows = details.ToArray();
    }
}
