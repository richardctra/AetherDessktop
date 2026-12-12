using AetherDesktop.Core.Models;

namespace AetherDesktop.Core.Interfaces;

public enum LoadState { New, Loaded, Migrated, Recovered, Reset, ReadOnly }
public record LoadResult(DesktopSettings Settings, LoadState State);

public interface ISettingsStore
{
    Task<LoadResult> LoadAsync(CancellationToken token = default);
    Task SaveAsync(DesktopSettings settings, CancellationToken token = default);
}
