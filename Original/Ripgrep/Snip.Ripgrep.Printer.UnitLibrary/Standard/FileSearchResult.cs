namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Everything the searcher found in one file, as the printer needs it.</summary>
/// <param name="Path">The path as ripgrep shows it, before <c>--path-separator</c> is applied.</param>
/// <param name="Lines">The matching and context lines, in file order.</param>
/// <param name="BytesSearched">The number of bytes searched in the file, for <c>--stats</c>.</param>
/// <param name="SearchElapsed">The time spent searching the file, for <c>--stats</c>.</param>
public sealed record FileSearchResult(string Path, IReadOnlyList<SearchedLine> Lines, long BytesSearched, TimeSpan SearchElapsed)
{
    /// <summary>Gets the number of matching (not context) lines.</summary>
    public long MatchedLineCount => Lines.Where(line => !line.IsContext).Sum(line => (long)line.LineCount);

    /// <summary>Gets the number of matches across the matching lines.</summary>
    public long MatchCount => Lines.Where(line => !line.IsContext).Sum(line => (long)line.Matches.Count);
}
