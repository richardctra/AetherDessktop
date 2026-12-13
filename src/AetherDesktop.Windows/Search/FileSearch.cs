using System.IO;
using System.Runtime.InteropServices;
using AetherDesktop.Core.Search;

namespace AetherDesktop.Windows.Search;

public sealed class FileSearch : ISearchProvider
{
    private readonly SemaphoreSlim gate = new(1);
    private readonly string[] roots;
    private readonly bool useIndex;
    public FileSearch() : this(DefaultRoots(), true) { }
    public FileSearch(IEnumerable<string> directories, bool useIndex)
    {
        roots = directories.Where(Local).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        this.useIndex = useIndex;
    }

    private static IEnumerable<string> DefaultRoots()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
    }

    private static bool Local(string path) => path.Length > 3 && char.IsAsciiLetter(path[0]) && path[1..3] == @":\" &&
        !path[3..].Contains(':') && !path.Any(char.IsControl);

    public async Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token)
    {
        if (query.Filter is not (null or ResultKind.File or ResultKind.Folder)) return [];
        var results = new List<SearchHit>();
        foreach (var root in roots)
            if (Directory.Exists(root)) Add(root, true, query, results);
        if (query.Term.Length < 2) return results;
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var before = results.Count;
            if (useIndex)
            {
                try { ReadIndex(query, results, token); }
                catch (Exception e) when (e is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }
            }
            if (results.Count == before || query.Filter != null)
                Scan(query, results, token);
            return results;
        }
        finally { gate.Release(); }
    }

    private static void Add(string path, bool folder, SearchQuery query, List<SearchHit> results)
    {
        var kind = folder ? ResultKind.Folder : ResultKind.File;
        if (query.Filter != null && query.Filter != kind) return;
        var name = Path.GetFileName(path);
        var alias = folder ? name.ToLowerInvariant() switch
        {
            "documents" => "documentos", "downloads" => "transferências",
            "pictures" => "imagens fotos", "desktop" => "área de trabalho",
            "music" => "músicas", "videos" => "vídeos", _ => ""
        } : "";
        if (query.Match(name, alias) != 0) results.Add(new(kind, name, path, alias, path));
    }

    public static string? IndexSql(SearchQuery query)
    {
        var words = query.Term.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => new string(word.Where(c => char.IsLetterOrDigit(c) || c is '.' or '-').ToArray()))
            .Where(word => word.Length > 0).Take(6).ToArray();
        if (words.Length == 0) return null;
        var type = query.Filter switch
        {
            ResultKind.Folder => " AND System.ItemType = 'Directory'",
            ResultKind.File => " AND System.ItemType <> 'Directory'",
            _ => ""
        };
        return "SELECT TOP 100 System.ItemUrl FROM SYSTEMINDEX WHERE " +
            string.Join(" AND ", words.Select(word => $"System.FileName LIKE '%{word}%'")) + type;
    }

    private static void ReadIndex(SearchQuery query, List<SearchHit> results, CancellationToken token)
    {
        var sql = IndexSql(query);
        if (sql == null) return;
        dynamic connection = Activator.CreateInstance(Type.GetTypeFromProgID("ADODB.Connection", true)!)!;
        dynamic? records = null, fields = null, column = null;
        try
        {
            connection.ConnectionTimeout = 2;
            connection.CommandTimeout = 2;
            connection.Open("Provider=Search.CollatorDSO.1;Extended Properties=\"Application=Windows\"");
            token.ThrowIfCancellationRequested();
            records = connection.Execute(sql);
            fields = records.Fields;
            column = fields[0];
            while (!records.EOF)
            {
                token.ThrowIfCancellationRequested();
                if (column.Value is string address && address.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
                {
                    var path = address[5..].Replace('/', '\\');
                    if (path.StartsWith(@"\\\", StringComparison.Ordinal)) path = path[3..];
                    if (!Local(path)) { records.MoveNext(); continue; }
                    var folder = Directory.Exists(path);
                    if (folder || File.Exists(path)) Add(path, folder, query, results);
                }
                records.MoveNext();
            }
        }
        finally
        {
            if (column != null) Marshal.ReleaseComObject(column);
            if (fields != null) Marshal.ReleaseComObject(fields);
            if (records != null) Marshal.ReleaseComObject(records);
            Marshal.ReleaseComObject(connection);
        }
    }

    private void Scan(SearchQuery query, List<SearchHit> results, CancellationToken token)
    {
        var queue = new Queue<(string Path, int Depth)>(roots.Select(r => (r, 0)));
        var options = new EnumerationOptions { IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System | FileAttributes.Hidden };
        var limit = Environment.TickCount64 + 250;
        int remaining = 5000;
        while (queue.TryDequeue(out var current))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                foreach (var item in new DirectoryInfo(current.Path).EnumerateFileSystemInfos("*", options))
                {
                    token.ThrowIfCancellationRequested();
                    if (--remaining < 0 || Environment.TickCount64 > limit || results.Count >= 120) return;
                    Add(item.FullName, item is DirectoryInfo, query, results);
                    if (item is DirectoryInfo && current.Depth < 4) queue.Enqueue((item.FullName, current.Depth + 1));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
