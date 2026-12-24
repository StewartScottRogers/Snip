using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Searches one file or stream as ripgrep's searcher does, line by line or, when a match may cross lines, as one text, and reports matches, context lines, context breaks and binary data.</summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
public sealed class LineSearcher(RipgrepMatcher matcher, SearcherOptions options)
{
    private byte Terminator => options.LineTerminator == LineTerminator.Nul ? (byte)0 : (byte)'\n';

    /// <summary>Searches <paramref name="input"/>, as <see cref="Search(Stream, SearchProgress)"/> does, without telling how far it got.</summary>
    /// <param name="input">The file or stream; it is left open.</param>
    /// <returns>What the search finds, in order.</returns>
    public IEnumerable<SearchEvent> Search(Stream input) => Search(input, new SearchProgress());

    /// <summary>Searches <paramref name="input"/>. The search is lazy: reading stops when the caller stops enumerating, as ripgrep's printer stops its searcher.</summary>
    /// <param name="input">The file or stream; it is left open.</param>
    /// <param name="progress">Tells how far the search has got.</param>
    /// <returns>What the search finds, in order.</returns>
    public IEnumerable<SearchEvent> Search(Stream input, SearchProgress progress)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(progress);
        if (options.MaxCount == 0)
        {
            return [];
        }

        return matcher.SearchesAcrossLines ? SearchWhole(input, progress) : SearchLines(input, progress);
    }

    private IEnumerable<SearchEvent> SearchWhole(Stream input, SearchProgress progress)
    {
        using Stream searched = SearchInput.Open(input, options, terminator: null);
        WholeText text = new(WholeText.ReadAll(searched, options.WholeTextLimit, options.BufferCapacity), Terminator);
        WholeTextSearch search = new(matcher, options, text);
        progress.Locate = search.Locate;
        foreach (SearchEvent found in search.Search())
        {
            yield return found;
        }
    }

    private IEnumerable<SearchEvent> SearchLines(Stream input, SearchProgress progress)
    {
        bool isMapped = options.DetectBinaryInFirstBufferOnly;
        using Stream searched = SearchInput.Open(input, options, isMapped ? null : Terminator);
        long? mappedLength = isMapped ? Math.Min(input.Length, options.MaxBytes ?? long.MaxValue) : null;
        LineByLineSearch search = new(matcher, options, Terminator, searched, mappedLength);
        progress.Locate = search.Locate;
        foreach (SearchEvent found in search.Search())
        {
            yield return found;
        }
    }
}
