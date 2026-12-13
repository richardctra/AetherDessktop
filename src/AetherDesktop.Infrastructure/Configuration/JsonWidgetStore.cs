using System.Text.Json;
using System.Text.Json.Serialization;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Infrastructure.Configuration;

public sealed class JsonWidgetStore(string root) : IWidgetStore
{
    private sealed record Document(int SchemaVersion, WidgetLayout Layout);
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true, AllowDuplicateProperties = false, PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter<WidgetKind>(allowIntegerValues: false) }
    };
    private readonly string file = Path.Combine(root, "config", "widgets.json");
    private readonly string backup = Path.Combine(root, "backups", "widgets.json");
    private readonly SemaphoreSlim gate = new(1);
    private bool writable;

    private static async Task<WidgetLayout?> ReadAsync(string path, CancellationToken token)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            if (stream.Length > 65536) return null;
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var value)
                || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var version)) return null;
            if (version > 1) throw new NotSupportedException();
            var doc = root.Deserialize<Document>(Options);
            return doc is { SchemaVersion: 1, Layout.Valid: true } ? doc.Layout : null;
        }
        catch (Exception ex) when (ex is JsonException or FileNotFoundException or DirectoryNotFoundException)
        { return null; }
    }

    public async Task<WidgetLoadResult> LoadAsync(CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            writable = false;
            var layout = await ReadAsync(file, token).ConfigureAwait(false);
            var state = LoadState.Loaded;
            if (layout == null)
            {
                layout = await ReadAsync(backup, token).ConfigureAwait(false);
                state = layout != null ? LoadState.Recovered :
                    File.Exists(file) || File.Exists(backup) ? LoadState.Reset : LoadState.New;
                if (File.Exists(file)) File.Move(file, file + ".corrupt", true);
            }
            writable = true;
            return new(layout ?? WidgetLayout.Defaults, state);
        }
        catch (NotSupportedException) { return new(WidgetLayout.Defaults, LoadState.ReadOnly); }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(WidgetLayout layout, CancellationToken token = default)
    {
        if (!layout.Valid) throw new InvalidDataException();
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!writable) throw new InvalidOperationException();
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            var temp = file + ".tmp";
            try
            {
                await using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None,
                                 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await JsonSerializer.SerializeAsync(stream, new Document(1, layout), Options, token).ConfigureAwait(false);
                    await stream.FlushAsync(token).ConfigureAwait(false);
                }
                token.ThrowIfCancellationRequested();
                if (File.Exists(file))
                {
                    var old = await ReadAsync(file, token).ConfigureAwait(false);
                    File.Replace(temp, file, old == null ? null : backup);
                }
                else File.Move(temp, file);
            }
            finally { File.Delete(temp); }
        }
        finally { gate.Release(); }
    }
}
