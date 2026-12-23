using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Searches one file or stream as ripgrep's searcher does, line by line or, when a match may cross lines, as one text, and reports matches, context lines, context breaks and binary data.</summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
public sealed class LineSearcher(RipgrepMatcher matcher, SearcherOptions options)
{
    private byte Terminator => options.LineTerminator == LineTerminator.Nul ? (byte)0 : (byte)'\n';

    /// <summary>Searches <paramref name="input"/>. The search is lazy: reading stops when the caller stops enumerating, as ripgrep's printer stops its searcher.</summary>
    /// <param name="input">The file or stream; it is left open.</param>
    /// <returns>What the search finds, in order.</returns>
    public IEnumerable<SearchEvent> Search(Stream input)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        if (options.MaxCount == 0)
        {
            return [];
        }

        return matcher.SearchesAcrossLines ? SearchWhole(input) : SearchLines(input);
    }

    private IEnumerable<SearchEvent> SearchWhole(Stream input)
    {
        using Stream searched = SearchInput.Open(input, options.Encoding, options.MaxBytes, terminator: null);
        WholeText text = new(WholeText.ReadAll(searched, options.WholeTextLimit, options.BufferCapacity), Terminator);
        foreach (SearchEvent found in new WholeTextSearch(matcher, options, text).Search())
        {
            yield return found;
        }
    }

    private IEnumerable<SearchEvent> SearchLines(Stream input)
    {
        using Stream searched = SearchInput.Open(input, options.Encoding, options.MaxBytes, options.DetectBinaryInFirstBufferOnly ? null : Terminator);
        LineReader reader = new(searched, Terminator, options.BinaryDetection, options.DetectBinaryInFirstBufferOnly, options.BufferCapacity);
        LineSelection selection = new(matcher, options, Terminator);
        foreach (ReadLine read in reader.ReadLines())
        {
            foreach (SearchEvent found in selection.Accept(read))
            {
                yield return found;
            }

            if (selection.Finished)
            {
                yield break;
            }
        }
    }
}
