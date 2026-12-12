using AetherDesktop.Core.Models;

namespace AetherDesktop.Core.Interfaces;

public record DockLoadResult(DockLayout Layout, LoadState State);

public interface IDockStore
{
    Task<DockLoadResult> LoadAsync(DockLayout defaults, CancellationToken token = default);
    Task SaveAsync(DockLayout layout, CancellationToken token = default);
}

public interface IDesktopWindows
{
    IReadOnlyList<RunningWindow> Snapshot();
    bool Activate(RunningWindow window, bool toggle);
    bool Launch(string path);
    DockLayout Defaults();
    bool CanPin(string path);
}
