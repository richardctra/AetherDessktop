using System.Globalization;
using System.Text;

namespace AetherDesktop.Core.Search;

public enum ResultKind { App, File, Folder, Setting, Calculation, Web, Shutdown, Restart, Sleep, Recent }

public sealed record SearchHit(ResultKind Kind, string Title, string Target, string Keywords = "", string Detail = "");

public sealed record SearchQuery(string Raw, string Term, ResultKind? Filter, bool English)
{
    public string Folded { get; } = Fold(Term);

    public static string Fold(string text)
    {
        if (text.Any(char.IsSurrogate)) text = string.Concat(text.EnumerateRunes().Select(r => r.ToString()));
        return new string(text.Normalize(NormalizationForm.FormD).Where(c =>
            CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
    }

    public static SearchQuery Parse(string input, bool english)
    {
        var raw = input.Trim();
        var pair = raw.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        ResultKind? kind = pair.Length != 2 ? null : Fold(pair[0]) switch
        {
            "app" or "aplicativo" or "programa" => ResultKind.App,
            "file" or "arquivo" => ResultKind.File,
            "folder" or "pasta" => ResultKind.Folder,
            "config" or "configuracao" or "settings" => ResultKind.Setting,
            "web" or "internet" => ResultKind.Web,
            "calc" or "calcular" => ResultKind.Calculation,
            _ => null
        };
        return new(raw, kind == null ? raw : pair[1], kind, english);
    }

    public int Match(string title, string aliases = "")
    {
        var name = Fold(title);
        if (name == Folded) return 100;
        if (name.StartsWith(Folded, StringComparison.Ordinal)) return 82;
        if (name.Contains(Folded, StringComparison.Ordinal)) return 66;
        var keys = name + " " + Fold(aliases);
        return Folded.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(word => keys.Contains(word, StringComparison.Ordinal)) ? 52 : 0;
    }
}

public interface ISearchProvider
{
    Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token);
}

public sealed class SearchEngine(IEnumerable<ISearchProvider> providers)
{
    public async Task<SearchHit[]> FindAsync(SearchQuery query, IReadOnlyDictionary<string, int> frequency,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (query.Term.Length is 0 or > 256 || query.Raw.Any(char.IsControl)) return [];
        if (query.Filter == null && Calculator.TryEvaluate(query.Term, out _))
            query = new SearchQuery(query.Raw, query.Term, ResultKind.Calculation, query.English);
        var groups = await Task.WhenAll(providers.Select(provider =>
            Task.Run(() => provider.FindAsync(query, token), token))).WaitAsync(token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return groups.SelectMany(g => g).Where(h => query.Filter == null || h.Kind == query.Filter)
            .DistinctBy(h => h.Kind + ":" + h.Target, StringComparer.OrdinalIgnoreCase)
            .Select(h => (Hit: h, Score: Score(h))).Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ThenBy(x => x.Hit.Title.Length)
            .ThenBy(x => x.Hit.Title, StringComparer.CurrentCultureIgnoreCase)
            .Take(40).Select(x => x.Hit).ToArray();

        int Score(SearchHit hit)
        {
            if (hit.Kind is ResultKind.Calculation or ResultKind.Web) return 180;
            if (hit.Kind is ResultKind.Shutdown or ResultKind.Restart or ResultKind.Sleep) return 140;
            var score = query.Match(hit.Title, hit.Keywords);
            if (score == 0) return 0;
            return hit.Kind != ResultKind.App ? score :
                score + 8 + Math.Min(16, frequency.GetValueOrDefault(hit.Target) * 2);
        }
    }
}

public sealed class CommandProvider : ISearchProvider
{
    public Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        SearchHit? hit = null;
        if (query.Filter == ResultKind.Web)
            hit = new(ResultKind.Web, query.Term, "https://www.google.com/search?q=" + Uri.EscapeDataString(query.Term));
        else if (query.Filter is null or ResultKind.Calculation && Calculator.TryEvaluate(query.Term, out var number))
        {
            var result = number.ToString("G29", CultureInfo.GetCultureInfo(query.English ? "en-US" : "pt-BR"));
            hit = new(ResultKind.Calculation, result, result, Detail: query.Term);
        }
        else if (query.Filter == null)
        {
            ResultKind? kind = query.Folded switch
            {
                "shutdown" or "desligar" => ResultKind.Shutdown,
                "restart" or "reiniciar" => ResultKind.Restart,
                "sleep" or "suspender" => ResultKind.Sleep,
                _ => null
            };
            if (kind.HasValue) hit = new(kind.Value, query.Term, kind.Value.ToString());
        }
        return Task.FromResult<IReadOnlyList<SearchHit>>(hit == null ? [] : [hit]);
    }
}
