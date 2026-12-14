using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using AetherDesktop.App.Modules.Settings;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;
using AetherDesktop.Windows.Monitoring;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;

namespace AetherDesktop.App.Modules.MenuBar;

public sealed partial class MenuBarViewModel(IWidgetStore store, SettingsViewModel settings, ILogger logger)
    : ObservableObject, IDisposable
{
    public ObservableCollection<WidgetViewModel> Items { get; } = [];
    private readonly Dictionary<WidgetKind, CancellationTokenSource> running = [];
    private readonly HashSet<Task> workers = [];
    private Task pending = Task.CompletedTask;
    private int revision;
    private bool ready;
    private MediaSessions? media;

    [ObservableProperty] private bool visible;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackgroundOpacity))]
    private int transparency;
    public double BackgroundOpacity => (100 - Transparency) / 100d;
    private CancellationTokenSource? sliderDelay;
    [ObservableProperty] private bool canEdit;
    [ObservableProperty] private bool failed;
    [ObservableProperty] private bool recovered;
    [ObservableProperty] private bool saving;
    public int ActiveCount => running.Count;

    public async Task InitializeAsync()
    {
        WidgetLoadResult result;
        try { result = await Task.Run(() => store.LoadAsync()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Warning("Widget configuration unavailable {ErrorType}", ex.GetType().Name);
            result = new(WidgetLayout.Defaults, LoadState.ReadOnly);
        }
        Visible = result.Layout.Visible;
        Transparency = result.Layout.Transparency;
        CanEdit = result.State != LoadState.ReadOnly;
        Recovered = result.State is LoadState.Reset or LoadState.Recovered;
        foreach (var item in result.Layout.Items) Items.Add(new(item, this));
        economy = settings.Economy;
        settings.PropertyChanged += SettingsChanged;
        ready = true;
        Refresh();
        if (CanEdit && result.State != LoadState.Loaded) Save();
    }

    private void SettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(settings.Economy)) economy = settings.Economy;
        if (e.PropertyName == nameof(settings.IsEnglish)) Refresh();
    }

    public void Move(WidgetViewModel item, int delta)
    {
        var index = Items.IndexOf(item);
        if (!CanEdit || index < 0 || index + delta < 0 || index + delta >= Items.Count) return;
        Items.Move(index, index + delta);
        Refresh();
        Save();
    }

    partial void OnTransparencyChanged(int value)
    {
        if (ready) Save(defer: true);
    }

    partial void OnVisibleChanged(bool value) => Changed();
    internal void Changed()
    {
        if (!ready) return;
        Refresh();
        Save();
    }

    private bool temporary;
    public WidgetLayout Capture() => new(Visible, Items.Select(item => new WidgetOption(item.Kind, item.Enabled)).ToArray(), Transparency);

    public void ApplyLayout(WidgetLayout layout, bool preview, bool persist = true)
    {
        if (!layout.Valid || !ready) return;
        ready = false;
        temporary = preview;
        VisibilityAndOrder();
        ready = true;
        Refresh();
        if (persist && !preview) Save();

        void VisibilityAndOrder()
        {
            Visible = layout.Visible;
            Transparency = layout.Transparency;
            for (int i = 0; i < layout.Items.Length; i++)
            {
                var option = layout.Items[i];
                var widget = Items.Single(x => x.Kind == option.Kind);
                widget.Enabled = option.Enabled;
                if (Items[i] != widget) Items.Move(Items.IndexOf(widget), i);
            }
        }
    }

    private volatile bool economy;
    private bool gaming;
    public bool Presented => Visible && !gaming;
    public void SetGaming(bool value)
    {
        if (gaming == value) return;
        gaming = value;
        OnPropertyChanged(nameof(Presented));
        if (ready) Refresh();
    }

    private bool centerOpen;

    public void SetCenterOpen(bool open)
    {
        centerOpen = open;
        if (ready) Refresh();
    }

    private void Refresh()
    {
        foreach (var item in Items)
        {
            var required = Presented && item.Enabled || centerOpen && item.IsMedia;
            if (required && !running.ContainsKey(item.Kind))
            {
                var source = new CancellationTokenSource();
                running[item.Kind] = source;
                var token = source.Token;
                var session = item.Kind == WidgetKind.Media ? media = new MediaSessions() : null;
                var task = Task.Run(() => WatchAsync(item, session, token));
                workers.Add(task);
                _ = ForgetAsync(task, source);
            }
            else if (!required && running.Remove(item.Kind, out var source))
            {
                source.Cancel();
                item.Sample = null;
                if (item.Kind == WidgetKind.Media) media = null;
            }
        }
        foreach (var item in Items) Format(item);
        OnPropertyChanged(nameof(ActiveCount));
    }

    private async Task ForgetAsync(Task task, CancellationTokenSource source)
    {
        try { await task; }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (Exception ex) { logger.Warning("Widget stopped {ErrorType}", ex.GetType().Name); }
        finally
        {
            workers.Remove(task);
            if (!running.ContainsValue(source)) source.Dispose();
        }
    }

    private void Format(WidgetViewModel item)
    {
        var thermal = Items.First(w => w.Kind == WidgetKind.Thermal);
        item.Format(settings.IsEnglish, thermal.Enabled, thermal.Sample as ThermalReading);
    }

    private async Task WatchAsync(WidgetViewModel item, MediaSessions? session, CancellationToken token)
    {
        if (token.IsCancellationRequested) return;
        var dispatcher = Application.Current.Dispatcher;
        void Publish(object? sample)
        {
            if (token.IsCancellationRequested) return;
            dispatcher.InvokeAsync(() =>
            {
                if (token.IsCancellationRequested) return;
                item.Sample = sample;
                Format(item);
                if (item.Kind == WidgetKind.Thermal)
                    foreach (var affected in Items.Where(w => w.Kind is WidgetKind.Cpu or WidgetKind.Gpu)) Format(affected);
            });
        }

        while (!token.IsCancellationRequested)
        {
            try
            {
                if (session != null)
                {
                    await session.ListenAsync(Publish, token);
                    return;
                }
                using var graphics = item.Kind == WidgetKind.Gpu ? new GraphicsSampler() : null;
                using var thermal = item.Kind == WidgetKind.Thermal ? new ThermalSampler() : null;
                var network = item.Kind == WidgetKind.Network ? new NetworkSampler() : null;
                CpuTime? previous = null;
                while (!token.IsCancellationRequested)
                {
                    Publish(item.Kind switch
                    {
                        WidgetKind.Cpu => SystemMetrics.Cpu(ref previous),
                        WidgetKind.Gpu => graphics!.Sample(),
                        WidgetKind.Thermal => thermal!.Sample(),
                        WidgetKind.Ram => SystemMetrics.Ram(),
                        WidgetKind.Network => network!.Sample(),
                        WidgetKind.Battery => SystemMetrics.Power(),
                        WidgetKind.Clock => DateTime.Now,
                        _ => null
                    });
                    await Task.Delay(WidgetSchedule.Delay(item.Kind, DateTime.Now, economy), token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.Warning("Widget {Widget} unavailable {ErrorType}", item.Kind, ex.GetType().Name);
                Publish(null);
                await Task.Delay(TimeSpan.FromMinutes(1), token);
            }
        }
    }

    internal async Task<bool> SendAsync(TransportAction action)
    {
        if (media == null || !running.TryGetValue(WidgetKind.Media, out var source)) return false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(source.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try { return await media.SendAsync(action, timeout.Token); }
        catch (Exception ex)
        {
            logger.Warning("Transport unavailable {ErrorType}", ex.GetType().Name);
            return false;
        }
    }

    private void Save(bool defer = false)
    {
        if (temporary || !CanEdit) return;
        sliderDelay?.Cancel();
        sliderDelay?.Dispose();
        sliderDelay = defer ? new CancellationTokenSource() : null;
        var snapshot = new WidgetLayout(Visible, Items.Select(w => new WidgetOption(w.Kind, w.Enabled)).ToArray(), Transparency);
        pending = PersistAsync(pending, snapshot, ++revision, sliderDelay?.Token ?? CancellationToken.None);
    }

    private async Task PersistAsync(Task prior, WidgetLayout layout, int version, CancellationToken delay)
    {
        Saving = true;
        await prior;
        if (version != revision) return;
        try
        {
            if (delay.CanBeCanceled) await Task.Delay(220, delay);
            await Task.Run(() => store.SaveAsync(layout));
            Failed = false;
        }
        catch (OperationCanceledException) when (delay.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Failed = true;
            logger.Warning("Widget save failed {ErrorType}", ex.GetType().Name);
        }
        finally { if (version == revision) Saving = false; }
    }

    public async Task FlushAsync()
    {
        await pending;
        if (Failed) { Save(); await pending; }
    }

    public async Task StopAsync()
    {
        Dispose();
        await Task.WhenAny(Task.WhenAll(workers.ToArray()), Task.Delay(1500));
    }

    public void Dispose()
    {
        ready = false;
        sliderDelay?.Dispose();
        sliderDelay = null;
        settings.PropertyChanged -= SettingsChanged;
        foreach (var source in running.Values) source.Cancel();
        running.Clear();
    }
}
