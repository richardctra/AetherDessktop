using CommunityToolkit.Mvvm.ComponentModel;

namespace AetherDesktop.App.Modules.ControlCenter;

public sealed record Level(string Device, int Percent, bool Muted = false, bool ChangeMute = false);

// Reads and writes share one queue per device. An old sample must never undo a drag.
public sealed partial class LevelControl(Func<Level?> read, Func<Level, Level?> write) : ObservableObject
{
    private readonly SemaphoreSlim gate = new(1);
    private int revision;
    private int value;
    private Level? reading;
    private CancellationToken lifetime;
    private bool pending;

    [ObservableProperty] private bool available;
    [ObservableProperty] private bool muted;
    [ObservableProperty] private bool failed;

    public int Value
    {
        get => value;
        set
        {
            if (reading == null || lifetime.IsCancellationRequested) return;
            int bounded = Math.Clamp(value, 0, 100);
            if (SetProperty(ref this.value, bounded)) Apply(reading with { Percent = bounded });
        }
    }

    public void ToggleMute()
    {
        if (!pending && reading != null && !lifetime.IsCancellationRequested)
            Apply(reading with { Muted = !Muted, ChangeMute = true });
    }

    public void Start(CancellationToken token)
    {
        lifetime = token;
        revision++;
        pending = Failed = false;
        Show(null);
    }

    public Task RefreshAsync() => pending ? Task.CompletedTask : RunAsync(null, revision, lifetime);
    public Task LastChange { get; private set; } = Task.CompletedTask;

    private void Apply(Level desired)
    {
        pending = true;
        LastChange = RunAsync(desired, ++revision, lifetime);
    }

    private async Task RunAsync(Level? desired, int id, CancellationToken token)
    {
        try
        {
            if (desired is { ChangeMute: false }) await Task.Delay(70, token);
            if (id != revision) return;
            await gate.WaitAsync(token);
            try
            {
                if (id != revision) return;
                var result = await Task.Run(() => desired == null ? read() : write(desired), token);
                if (token.IsCancellationRequested || id != revision) return;
                if (desired != null) Failed = result == null;
                Show(result);
            }
            finally { gate.Release(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            if (id != revision || token.IsCancellationRequested) return;
            Failed = desired != null;
            Show(null);
        }
        finally { if (id == revision && desired != null) pending = false; }
    }

    private void Show(Level? level)
    {
        reading = level;
        Available = level != null;
        Muted = level?.Muted == true;
        SetProperty(ref value, level?.Percent ?? 0, nameof(Value));
    }
}
