using AetherDesktop.Core.Models;

namespace AetherDesktop.Core.Interfaces;

public sealed record WidgetLoadResult(WidgetLayout Layout, LoadState State);

public interface IWidgetStore
{
    Task<WidgetLoadResult> LoadAsync(CancellationToken token = default);
    Task SaveAsync(WidgetLayout layout, CancellationToken token = default);
}
