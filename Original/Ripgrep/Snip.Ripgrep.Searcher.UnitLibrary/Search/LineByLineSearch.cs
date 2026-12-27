using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Searches one file or stream line by line, one buffer at a time, and follows how far ripgrep says it has got.</summary>
internal sealed class LineByLineSearch
{
    private readonly LineReader reader;
    private readonly LineSelection selection;
    private readonly long? mappedLength;
    private bool toldBinary;
    private bool hasReadEverything;

    /// <summary>Prepares a search.</summary>
    /// <param name="matcher">Selects lines.</param>
    /// <param name="options">The search options.</param>
    /// <param name="searched">The bytes to search.</param>
    /// <param name="mappedLength">How many bytes there are, when ripgrep maps the file and so has all of it in one buffer; otherwise null.</param>
    internal LineByLineSearch(RipgrepMatcher matcher, SearcherOptions options, Stream searched, long? mappedLength)
    {
        this.mappedLength = mappedLength;
        reader = new LineReader(searched, LineText.LastByteOf(options.LineTerminator), options);
        selection = new LineSelection(matcher, options, new InvertedSearchPosition(matcher, reader, options.LineTerminator, mappedLength));
    }

    /// <summary>Searches to the end, or until nothing more can be reported.</summary>
    /// <returns>What is found, in order.</returns>
    internal IEnumerable<SearchEvent> Search()
    {
        while (!selection.Finished && !hasReadEverything)
        {
            hasReadEverything = !reader.Fill(mappedLength is null ? selection.KeepFrom : long.MaxValue);
            foreach (SearchEvent found in FoundBinary().Concat(SearchBuffer()))
            {
                yield return found;
            }
        }

        foreach (SearchEvent found in EndMappedBuffer())
        {
            yield return found;
        }
    }

    /// <summary>How far ripgrep says it has searched.</summary>
    internal long Locate() => hasReadEverything && !selection.AwaitsMatch ? reader.SearchedEnd : selection.Locate();

    // A mapped file's one buffer ends where the file does.
    private IEnumerable<SearchEvent> EndMappedBuffer() =>
        mappedLength is long length && !selection.Finished ? selection.EndBuffer(length) : [];

    private IEnumerable<SearchEvent> FoundBinary()
    {
        if (!toldBinary && reader.BinaryOffset is long offset)
        {
            toldBinary = true;
            yield return SearchEvent.BinaryData(offset);
        }
    }

    private IEnumerable<SearchEvent> SearchBuffer()
    {
        foreach (ReadLine line in reader.Lines)
        {
            foreach (SearchEvent found in selection.Accept(line))
            {
                yield return found;
            }

            if (selection.Finished)
            {
                yield break;
            }
        }

        if (mappedLength is null)
        {
            foreach (SearchEvent found in selection.EndBuffer(reader.LinesEnd))
            {
                yield return found;
            }
        }
    }
}
