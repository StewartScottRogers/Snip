namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Everything the searcher found in one file, for a caller that has all of its lines at hand.</summary>
/// <param name="Path">The path as ripgrep shows it, before <c>--path-separator</c> is applied.</param>
/// <param name="Lines">The matching and context lines, in file order.</param>
/// <param name="BytesSearched">The number of bytes searched in the file, for <c>--stats</c>.</param>
/// <param name="SearchElapsed">The time spent searching the file, for <c>--stats</c>.</param>
public sealed record FileSearchResult(string Path, IReadOnlyList<SearchedLine> Lines, long BytesSearched, TimeSpan SearchElapsed)
{
    /// <summary>Gets the offset of the first NUL byte found in the file, or <see langword="null"/> when none was found or looked for.</summary>
    public long? BinaryOffset { get; init; }

    /// <summary>Gets the file's totals, its matching lines and matches counted.</summary>
    public FileSearchTotals Totals => new(
        Path,
        Lines.Where(line => !line.IsContext).Sum(line => (long)line.LineCount),
        Lines.Where(line => !line.IsContext).Sum(line => (long)line.Matches.Count),
        BytesSearched,
        SearchElapsed)
    {
        BinaryOffset = BinaryOffset,
    };
}
