using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>
/// The matcher's two caches, translated from fzf 0.76.0's <c>mergerCache</c> (<c>src/matcher.go</c>) and
/// <c>ChunkCache</c> (<c>src/cache.go</c>): whole results by query while the items stay the same, and the items a query
/// matched, which narrow the search for a longer query that contains its key.
/// </summary>
/// <remarks>Used only by the matcher's one running search, so it takes no lock.</remarks>
internal sealed class FzfResultCache
{
    // fzf keeps a result only while it has fewer matches than mergerCacheMax.
    private const int ResultCacheMaximum = 100_000;

    // fzf keeps a chunk's matches only when they are at most a fifth of it (queryCacheMax = chunkSize / 5).
    private const int ScopeCacheDivisor = 5;

    private readonly Dictionary<string, FzfMatchResult> results = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CachedScope> scopes = new(StringComparer.Ordinal);
    private FzfRevision revision;
    private bool sort = true;
    private int readCount;

    /// <summary>Forgets what no longer holds for the request: everything when the revision or the sort changed, the whole results when items arrived.</summary>
    /// <param name="request">The request about to run.</param>
    public void Prepare(FzfMatchRequest request)
    {
        if (request.Revision != revision || request.Sort != sort)
        {
            scopes.Clear();
            results.Clear();
            revision = request.Revision;
            sort = request.Sort;
        }

        if (request.Items.ReadCount != readCount)
        {
            results.Clear();
            readCount = request.Items.ReadCount;
        }
    }

    /// <summary>Finds the result of the same query over the same items, final or not as the request is.</summary>
    /// <param name="queryText">The query searched.</param>
    /// <param name="request">The request.</param>
    /// <returns>The cached result, or <see langword="null"/>.</returns>
    public FzfMatchResult? FindResult(string queryText, FzfMatchRequest request) =>
        results.TryGetValue(queryText, out FzfMatchResult? cached) && cached.IsFinal == request.IsFinal ? cached : null;

    /// <summary>Keeps a result while it is small enough.</summary>
    /// <param name="queryText">The query searched.</param>
    /// <param name="result">Its result.</param>
    public void RememberResult(string queryText, FzfMatchResult result)
    {
        if (result.Count < ResultCacheMaximum)
        {
            results[queryText] = result;
        }
    }

    /// <summary>
    /// Returns the items a query must be matched against: those a cached query whose key is the key itself (when
    /// cacheable), or its longest prefix or suffix, matched, followed by every item read after that search; otherwise
    /// every candidate.
    /// </summary>
    /// <param name="key">The query's cache key.</param>
    /// <param name="items">The items to search.</param>
    /// <returns>The items to match, in input order.</returns>
    public IReadOnlyList<FzfSessionItem> Scope(FzfQueryCacheKey key, FzfItemSnapshot items)
    {
        if (Lookup(key) is not CachedScope cached)
        {
            return items.Candidates;
        }

        int firstIndex = items.ReadCount - items.Candidates.Count;
        List<FzfSessionItem> scope = [.. cached.Matched.Where(item => item.Index >= firstIndex)];
        scope.AddRange(items.Candidates.Skip(Math.Max(0, cached.ReadCount - firstIndex)));
        return scope;
    }

    /// <summary>Keeps the items a cacheable query matched, when they are at most a fifth of the candidates.</summary>
    /// <param name="key">The query's cache key.</param>
    /// <param name="items">The items searched.</param>
    /// <param name="matched">The items the query matched, in input order.</param>
    public void RememberScope(FzfQueryCacheKey key, FzfItemSnapshot items, IReadOnlyList<FzfSessionItem> matched)
    {
        if (key.IsCacheable && key.Key.Length > 0 && matched.Count * ScopeCacheDivisor <= items.Candidates.Count)
        {
            scopes[key.Key] = new CachedScope(items.ReadCount, matched);
        }
    }

    // fzf's ChunkCache.Lookup (the key itself, only for a cacheable query) then Search (shorter prefixes and suffixes).
    private CachedScope? Lookup(FzfQueryCacheKey key)
    {
        string text = key.Key;
        if (key.IsCacheable && scopes.TryGetValue(text, out CachedScope? exact))
        {
            return exact;
        }

        for (int cut = 1; cut < text.Length; cut++)
        {
            if (scopes.TryGetValue(text[..^cut], out CachedScope? prefix))
            {
                return prefix;
            }

            if (scopes.TryGetValue(text[cut..], out CachedScope? suffix))
            {
                return suffix;
            }
        }

        return null;
    }

    private sealed record CachedScope(int ReadCount, IReadOnlyList<FzfSessionItem> Matched);
}
