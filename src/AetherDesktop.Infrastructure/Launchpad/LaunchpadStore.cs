using System.Text.Json;
using AetherDesktop.Core.Launchpad;
using AetherDesktop.Core.Interfaces;

namespace AetherDesktop.Infrastructure.Launchpad;

public sealed class LaunchpadStore(string root)
{
    private readonly string path = Path.Combine(root, "config", "launchpad.json");
    private readonly string backup = Path.Combine(root, "backups", "launchpad.json");
    private readonly SemaphoreSlim gate = new(1);
    private bool writable;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true, RespectRequiredConstructorParameters = true, AllowDuplicateProperties = false
    };

    private static async Task<LaunchpadLayout?> ReadAsync(string file, CancellationToken token)
    {
        try
        {
            await using var stream = File.OpenRead(file);
            if (stream.Length > 8 * 1024 * 1024) throw new NotSupportedException();
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
            var node = doc.RootElement;
            if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty("schemaVersion", out var schema) ||
                schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version)) return null;
            if (version > 1) throw new NotSupportedException();
            var layout = node.Deserialize<LaunchpadLayout>(Json);
            return layout?.Valid() == true ? layout : null;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException or JsonException)
        { return null; }
    }

    public async Task<(LaunchpadLayout Layout, LoadState State)> LoadAsync(CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            writable = false;
            var current = await ReadAsync(path, token).ConfigureAwait(false);
            var state = LoadState.Loaded;
            if (current == null)
            {
                current = await ReadAsync(backup, token).ConfigureAwait(false);
                state = current != null ? LoadState.Recovered : File.Exists(path) ? LoadState.Reset : LoadState.New;
                if (File.Exists(path)) File.Move(path, path + ".corrupt", true);
            }
            writable = true;
            return (current ?? LaunchpadLayout.Default, state);
        }
        catch (NotSupportedException) { return (LaunchpadLayout.Default, LoadState.ReadOnly); }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(LaunchpadLayout layout, CancellationToken token = default)
    {
        if (!layout.Valid()) throw new InvalidDataException();
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!writable) throw new InvalidOperationException();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            var temp = path + ".tmp";
            try
            {
                await using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write,
                    FileShare.None, 8192, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await JsonSerializer.SerializeAsync(output, layout, Json, token).ConfigureAwait(false);
                    await output.FlushAsync(token).ConfigureAwait(false);
                }
                token.ThrowIfCancellationRequested();
                if (File.Exists(path))
                {
                    var previous = await ReadAsync(path, token).ConfigureAwait(false);
                    File.Replace(temp, path, previous == null ? null : backup);
                }
                else File.Move(temp, path);
            }
            finally { File.Delete(temp); }
        }
        finally { gate.Release(); }
    }
}
