using System.Text.Json;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Infrastructure.Search;

public sealed class SearchStore(string root)
{
    private readonly string config = Path.Combine(root, "config", "hotkeys.json");
    private readonly string backup = Path.Combine(root, "backups", "hotkeys.json");
    private readonly string history = Path.Combine(root, "history", "search.json");
    private readonly SemaphoreSlim gate = new(1);
    private bool writable;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true, RespectRequiredConstructorParameters = true, AllowDuplicateProperties = false
    };

    public async Task<(SearchOptions Options, SearchHistory Recent)> LoadAsync(CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            writable = false;
            var options = await ReadAsync<SearchOptions>(config, token) ?? await ReadAsync<SearchOptions>(backup, token)
                ?? SearchOptions.Default;
            var recent = await ReadAsync<SearchHistory>(history, token);
            writable = true;
            return (options, options.Remember && recent != null ? recent : SearchHistory.Empty);
        }
        finally { gate.Release(); }
    }

    private static async Task<T?> ReadAsync<T>(string file, CancellationToken token) where T : class
    {
        if (!File.Exists(file)) return null;
        try
        {
            await using var stream = File.OpenRead(file);
            if (stream.Length > 512 * 1024) throw new InvalidDataException();
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
            var node = doc.RootElement;
            if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty("schemaVersion", out var schema)
                || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out int version))
                throw new JsonException();
            if (version > 1) throw new NotSupportedException();
            var data = node.Deserialize<T>(Json);
            if (data is SearchOptions { SchemaVersion: 1, Shortcut: { } key } && key.IsValid()) return data;
            if (data is SearchHistory { SchemaVersion: 1, Queries.Length: <= 20, Usage.Count: <= 100 } recent &&
                recent.Queries.All(q => q is { Length: > 0 and <= 256 } && !q.Any(char.IsControl)) &&
                recent.Usage.All(p => p.Value is >= 0 and <= 10000)) return data;
            throw new JsonException();
        }
        catch (JsonException)
        {
            if (typeof(T) == typeof(SearchOptions)) File.Move(file, file + ".corrupt", true);
            else File.Delete(file);
            return null;
        }
    }

    public async Task SaveAsync(SearchOptions options, SearchHistory recent, CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!writable || !options.Shortcut.IsValid() || options.SchemaVersion != 1) throw new InvalidOperationException();
            if (!options.Remember || recent.Queries.Length == 0)
            {
                if (File.Exists(history)) File.Delete(history);
            }
            else await WriteAsync(history, recent, null, token);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            if (await ReadAsync<SearchOptions>(config, token) != options)
                await WriteAsync(config, options, backup, token);
        }
        finally { gate.Release(); }
    }

    private static async Task WriteAsync<T>(string path, T data, string? previous, CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        try
        {
            await using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(output, data, Json, token);
                await output.FlushAsync(token);
            }
            token.ThrowIfCancellationRequested();
            if (File.Exists(path)) File.Replace(temp, path, previous);
            else File.Move(temp, path);
        }
        finally { File.Delete(temp); }
    }
}
