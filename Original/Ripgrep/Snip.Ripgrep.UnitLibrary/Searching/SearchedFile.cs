using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Searching;

/// <summary>What is known of a file when its search has ended. Its lines were printed as they were found.</summary>
/// <param name="Totals">How much was found and searched. A matching line that a NUL byte before it kept from being printed counts too.</param>
/// <param name="Binary">Where the first NUL byte is and what it did; null when none was found.</param>
internal sealed record SearchedFile(FileSearchTotals Totals, BinaryFinding? Binary)
{
    /// <summary>Whether a line matches, printed or not.</summary>
    public bool HasMatchingLine => Totals.MatchedLines > 0;

    /// <summary>
    /// Whether the count, the path or the answer of a summary mode is left out: once a NUL byte stopped the search of a
    /// file a walk found, ripgrep would report too small a number.
    /// </summary>
    public bool IsSummarySuppressed => Binary is { StoppedSearch: true };
}
