namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// The lines bat 0.27.0's <c>--diff</c> (<c>-d</c>) shows: each changed line with <c>--diff-context</c> lines
/// on each side, and only inputs that have changes.
/// </summary>
public static class DiffContextLines
{
    /// <summary>bat's <c>--diff-context</c> default.</summary>
    public const int DefaultContext = 2;

    /// <summary>
    /// Returns whether <c>--diff</c> prints an input at all: bat skips, header included, a file with no
    /// changes, a file outside a repository and any input that is not a file.
    /// </summary>
    /// <param name="changes">The input's changes, or <see langword="null"/> when it has none to read.</param>
    /// <returns><see langword="true"/> when at least one line changed.</returns>
    public static bool PrintsInput(IReadOnlyDictionary<int, LineChange>? changes) => changes is { Count: > 0 };

    /// <summary>
    /// Returns the ranges of lines to print, in order, overlapping and touching ranges merged.
    /// </summary>
    /// <param name="changes">The input's changes.</param>
    /// <param name="context">The lines of context on each side of a change.</param>
    /// <returns>Inclusive ranges of line numbers, from 1.</returns>
    public static IReadOnlyList<(int First, int Last)> Ranges(IReadOnlyDictionary<int, LineChange> changes, int context)
    {
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentOutOfRangeException.ThrowIfNegative(context);
        List<(int First, int Last)> ranges = [];
        foreach (int line in changes.Keys.Order())
        {
            int first = Math.Max(line - context, 1);
            int last = (int)Math.Min((long)line + context, int.MaxValue);
            if (ranges.Count > 0 && first <= (long)ranges[^1].Last + 1)
            {
                ranges[^1] = (ranges[^1].First, Math.Max(ranges[^1].Last, last));
                continue;
            }

            ranges.Add((first, last));
        }

        return ranges;
    }

    /// <summary>Returns whether a line falls in one of the ranges.</summary>
    /// <param name="ranges">The ranges from <see cref="Ranges"/>.</param>
    /// <param name="lineNumber">The line's number, from 1.</param>
    /// <returns><see langword="true"/> when <c>--diff</c> prints the line.</returns>
    public static bool IsShown(IReadOnlyList<(int First, int Last)> ranges, int lineNumber)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        return ranges.Any(range => lineNumber >= range.First && lineNumber <= range.Last);
    }
}
