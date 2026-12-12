using System.Globalization;
using System.Text.Json;
using AetherDesktop.Core.Interfaces;
using AetherDesktop.Core.Models;

namespace AetherDesktop.Infrastructure.Configuration;

public sealed class JsonSettingsStore(string root, CultureInfo system) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false
    };
    private readonly string path = Path.Combine(root, "config", "settings.json");
    private readonly string backup = Path.Combine(root, "backups", "settings.json");
    private readonly SemaphoreSlim gate = new(1);
    private bool writable;

    public async Task<LoadResult> LoadAsync(CancellationToken token = default)
    {
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            writable = false;
            try
            {
                var main = await ReadAsync(path, token).ConfigureAwait(false);
                if (main is not null)
                {
                    writable = true;
                    return main;
                }

                var previous = await ReadAsync(backup, token).ConfigureAwait(false);
                // Never rotate damaged data over a valid backup.
                var damaged = File.Exists(path);
                if (damaged)
                    File.Move(path, path + ".corrupt", true);

                writable = true;
                if (previous is not null)
                    return previous with { State = LoadState.Recovered };

                return new(DesktopSettings.Defaults(system),
                    damaged || File.Exists(backup) ? LoadState.Reset : LoadState.New);
            }
            catch (NotSupportedException)
            {
                return new(DesktopSettings.Defaults(system), LoadState.ReadOnly);
            }
        }
        finally { gate.Release(); }
    }

    private static async Task<LoadResult?> ReadAsync(string file, CancellationToken token)
    {
        try
        {
            await using var input = File.OpenRead(file);
            if (input.Length > 65536) return null;
            using var document = await JsonDocument.ParseAsync(input, cancellationToken: token).ConfigureAwait(false);
            var data = document.RootElement;
            if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("schemaVersion", out var node)
                || node.ValueKind != JsonValueKind.Number || !node.TryGetInt32(out var schema) || schema < 1)
                return null;
            if (schema > DesktopSettings.CurrentSchema) throw new NotSupportedException();
            string[] required = ["language", "theme", "opacity"];
            if (required.Any(field => !data.TryGetProperty(field, out _)) ||
                (schema >= 2 && !data.TryGetProperty("accent", out _))) return null;

            var settings = data.Deserialize<DesktopSettings>(Options)!;
            if (schema == 1)
                settings = settings with { SchemaVersion = 2, Accent = DesktopSettings.Palette[0] };
            settings.Validate();
            return new(settings, schema == 1 ? LoadState.Migrated : LoadState.Loaded);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException
            or JsonException or InvalidDataException) { return null; }
    }

    public async Task SaveAsync(DesktopSettings settings, CancellationToken token = default)
    {
        settings.Validate();
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!writable) throw new InvalidOperationException("Load supported settings before saving.");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            var temporary = path + ".tmp";
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write,
                    FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await JsonSerializer.SerializeAsync(stream, settings, Options, token).ConfigureAwait(false);
                    await stream.FlushAsync(token).ConfigureAwait(false);
                }
                token.ThrowIfCancellationRequested();
                if (File.Exists(path))
                {
                    var existing = await ReadAsync(path, token).ConfigureAwait(false);
                    File.Replace(temporary, path, existing is null ? null : backup);
                }
                else File.Move(temporary, path);
            }
            finally { File.Delete(temporary); }
        }
        finally { gate.Release(); }
    }
}
