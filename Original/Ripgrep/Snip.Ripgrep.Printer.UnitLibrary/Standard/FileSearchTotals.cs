namespace Snip.Ripgrep.Printer.Standard;

/// <summary>What is known of a searched file once its search has ended, without its lines.</summary>
/// <param name="Path">The path as ripgrep shows it, before <c>--path-separator</c> is applied.</param>
/// <param name="MatchedLines">The number of matching (not context) lines.</param>
/// <param name="Matches">The number of matches in them.</param>
/// <param name="BytesSearched">The number of bytes searched in the file, for <c>--stats</c>.</param>
/// <param name="SearchElapsed">The time spent searching the file, for <c>--stats</c>.</param>
public sealed record FileSearchTotals(string Path, long MatchedLines, long Matches, long BytesSearched, TimeSpan SearchElapsed)
{
    /// <summary>Gets the offset of the first NUL byte found in the file, or <see langword="null"/> when none was found or looked for.</summary>
    public long? BinaryOffset { get; init; }
}
