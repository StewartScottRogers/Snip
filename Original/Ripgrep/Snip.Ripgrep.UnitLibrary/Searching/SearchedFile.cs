using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>What the search of one file found.</summary>
/// <param name="Path">The path as ripgrep prints it.</param>
/// <param name="Lines">The matching lines, and the context lines when lines are printed, in file order.</param>
/// <param name="UnprintedMatch">
/// The matching line after a NUL byte that ended the search: it counts, but the binary file message is printed in its
/// place. Null when there is none.
/// </param>
/// <param name="Binary">Where the first NUL byte is and what it did; null when none was found.</param>
/// <param name="BytesSearched">How many bytes were searched.</param>
/// <param name="Elapsed">How long that took.</param>
internal sealed record SearchedFile(string Path, IReadOnlyList<SearchedLine> Lines, SearchedLine? UnprintedMatch, BinaryFinding? Binary, long BytesSearched, TimeSpan Elapsed)
{
    /// <summary>Whether a line matches, printed or not.</summary>
    public bool HasMatchingLine => UnprintedMatch is not null || Lines.Any(line => !line.IsContext);

    /// <summary>
    /// Whether the count, the path or the answer of a summary mode is left out: once a NUL byte stopped the search of a
    /// file a walk found, ripgrep would report too small a number.
    /// </summary>
    public bool IsSummarySuppressed => Binary is { StoppedSearch: true };

    /// <summary>Everything found, for the printers and the statistics.</summary>
    public FileSearchResult ToResult() =>
        new(Path, UnprintedMatch is SearchedLine line ? [.. Lines, line] : Lines, BytesSearched, Elapsed);
}
