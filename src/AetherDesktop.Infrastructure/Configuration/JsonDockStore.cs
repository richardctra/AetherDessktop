using System.Text.Json;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Infrastructure.Configuration;

public sealed class JsonDockStore(string root) : IDockStore
{
    private const int Schema = 3;
    private sealed record Document(int SchemaVersion, string[] Pins, DockOptions? Options);
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false
    };

    private readonly string file = Path.Combine(root, "config", "dock.json");
    private readonly string backup = Path.Combine(root, "backups", "dock.json");
    private readonly SemaphoreSlim gate = new(1);
    private bool writable;

    private static async Task<DockLoadResult?> ReadAsync(string path, CancellationToken token)
    {
        try
        {
            await using var input = File.OpenRead(path);
            if (input.Length > 256 * 1024) return null;
            using var json = await JsonDocument.ParseAsync(input, cancellationToken: token).ConfigureAwait(false);
            var data = json.RootElement;
            if (data.ValueKind == JsonValueKind.Array)
                return new(new DockLayout(data.Deserialize<string[]>(Options)!), LoadState.Migrated);
            if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("schemaVersion", out var version)
                || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number)) return null;
            if (number > Schema) throw new NotSupportedException();
            if (number < 1 || data.Deserialize<Document>(Options) is not { Pins: { } paths } doc) return null;
            if (number == 1) return new(new DockLayout(paths), LoadState.Migrated);
            if (doc.Options == null) return null;
            return new(new DockLayout(paths, doc.Options), LoadState.Loaded);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException
            or FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    public async Task<DockLoadResult> LoadAsync(DockLayout defaults, CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            writable = false;
            var result = await ReadAsync(file, token).ConfigureAwait(false);
            if (result == null)
            {
                var previous = await ReadAsync(backup, token).ConfigureAwait(false);
                var damaged = File.Exists(file);
                if (damaged) File.Move(file, file + ".corrupt", true);
                result = previous is null
                    ? new(defaults, damaged || File.Exists(backup) ? LoadState.Reset : LoadState.New)
                    : previous with { State = LoadState.Recovered };
            }
            writable = true;
            return result;
        }
        catch (NotSupportedException) { return new(defaults, LoadState.ReadOnly); }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(DockLayout layout, CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!writable) throw new InvalidOperationException("Load a supported layout before saving.");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            var temporary = file + ".tmp";
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write,
                                 FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    var version = layout.Pins.Any(Core.Launchpad.CatalogApp.IsId) ? Schema : 2;
                    var document = new Document(version, layout.Pins.ToArray(), layout.Options);
                    await JsonSerializer.SerializeAsync(stream, document, Options, token).ConfigureAwait(false);
                    await stream.FlushAsync(token).ConfigureAwait(false);
                }
                token.ThrowIfCancellationRequested();
                if (File.Exists(file))
                {
                    var old = await ReadAsync(file, token).ConfigureAwait(false);
                    File.Replace(temporary, file, old is null ? null : backup);
                }
                else File.Move(temporary, file);
            }
            finally { File.Delete(temporary); }
        }
        finally { gate.Release(); }
    }
}
