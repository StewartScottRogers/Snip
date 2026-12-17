namespace Snip.Ripgrep.Printer.Standard;

/// <summary>The totals ripgrep's <c>--stats</c> reports, gathered as files are printed.</summary>
public sealed class SearchStatistics
{
    /// <summary>Gets the number of matches.</summary>
    public long Matches { get; private set; }

    /// <summary>Gets the number of matching lines.</summary>
    public long MatchedLines { get; private set; }

    /// <summary>Gets the number of files with at least one matching line.</summary>
    public long FilesWithMatches { get; private set; }

    /// <summary>Gets the number of files searched.</summary>
    public long FilesSearched { get; private set; }

    /// <summary>Gets the number of bytes searched.</summary>
    public long BytesSearched { get; private set; }

    /// <summary>Gets the time spent searching, summed over the files.</summary>
    public TimeSpan SearchElapsed { get; private set; }

    /// <summary>Adds one searched file's totals.</summary>
    /// <param name="file">The file's search result.</param>
    public void Add(FileSearchResult file)
    {
        ArgumentNullException.ThrowIfNull(file);
        long matchedLines = file.MatchedLineCount;
        Matches += file.MatchCount;
        MatchedLines += matchedLines;
        FilesWithMatches += matchedLines > 0 ? 1 : 0;
        FilesSearched++;
        BytesSearched += file.BytesSearched;
        SearchElapsed += file.SearchElapsed;
    }
}
