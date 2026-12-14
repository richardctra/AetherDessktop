using System.Text.Json;
using AetherDesktop.Core.Personalization;

namespace AetherDesktop.Infrastructure.Personalization;

public sealed class StyleStore(string root)
{
    private readonly string file = Path.Combine(root, "config", "styles.json");
    private readonly string backup = Path.Combine(root, "backups", "styles.json");
    private readonly SemaphoreSlim gate = new(1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false, WriteIndented = true, RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    private static async Task<T> Read<T>(string path, int limit) where T : class
    {
        await using var input = File.OpenRead(path);
        if (input.Length > limit) throw new InvalidDataException();
        using var doc = await JsonDocument.ParseAsync(input).ConfigureAwait(false);
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !doc.RootElement.TryGetProperty("version", out var node) || node.ValueKind != JsonValueKind.Number ||
            !node.TryGetInt32(out var version)) throw new InvalidDataException();
        if (version > 1) throw new NotSupportedException();
        return doc.RootElement.Deserialize<T>(Json) ?? throw new InvalidDataException();
    }

    public async Task<(StyleBook Book, bool Recovered)> LoadAsync()
    {
        foreach (string path in new[] { file, backup })
        {
            if (!File.Exists(path)) continue;
            try
            {
                var book = await Read<StyleBook>(path, 32 * 1024 * 1024).ConfigureAwait(false);
                if (!book.Valid) throw new InvalidDataException();
                return (book, path == backup);
            }
            catch (Exception e) when (e is InvalidDataException or JsonException)
            {
                if (path == file) File.Move(file, file + ".corrupt", true);
            }
        }
        return (StyleBook.Default, File.Exists(file + ".corrupt"));
    }

    public async Task SaveAsync(StyleBook book)
    {
        if (!book.Valid) throw new InvalidDataException();
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    16384, FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await JsonSerializer.SerializeAsync(stream, book, Json).ConfigureAwait(false);
                    if (stream.Length > 32 * 1024 * 1024) throw new InvalidDataException();
                }
                if (File.Exists(file)) File.Replace(temp, file, backup);
                else File.Move(temp, file);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { gate.Release(); }
    }

    public static async Task<StyleProfile> ImportAsync(string path)
    {
        var profile = await Read<StyleProfile>(path, 10 * 1024 * 1024).ConfigureAwait(false);
        return profile.Valid ? profile : throw new InvalidDataException();
    }

    public static async Task ExportAsync(string path, StyleProfile profile)
    {
        if (!profile.Valid) throw new InvalidDataException();
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var output = new FileStream(temp, FileMode.CreateNew))
                await JsonSerializer.SerializeAsync(output, profile, Json).ConfigureAwait(false);
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
