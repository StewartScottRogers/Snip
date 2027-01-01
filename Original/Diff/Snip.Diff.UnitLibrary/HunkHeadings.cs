using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// What heads a hunk under <c>-F</c> and <c>-p</c>: the last line of the first file before the hunk that an expression matches,
/// without its leading and trailing white space and cut to 40 bytes. Each line is looked at once, so hunks are asked for in order.
/// </summary>
/// <param name="lines">The first file's lines.</param>
/// <param name="patterns">The expressions; with none there are no headings.</param>
/// <param name="cancellation">Stops the search.</param>
internal sealed class HunkHeadings(LineSet lines, IReadOnlyList<LinePattern> patterns, CancellationToken cancellation)
{
    private const int LongestHeading = 40;

    private int searched;
    private int found = -1;

    /// <summary>The heading of the hunk that starts at a line.</summary>
    /// <param name="start">The hunk's first line, from 0; no earlier than the one asked before.</param>
    /// <returns>The heading, or <see langword="null"/> when no line before matches.</returns>
    public ReadOnlyMemory<byte>? Before(int start)
    {
        if (patterns.Count == 0)
        {
            return null;
        }

        for (int index = start - 1; index >= searched; index--)
        {
            cancellation.ThrowIfCancellationRequested();
            if (patterns.Any(pattern => pattern.Matches(lines[index].Span)))
            {
                found = index;
                break;
            }
        }

        searched = start;
        return found < 0 ? default(ReadOnlyMemory<byte>?) : Trimmed(lines[found]);
    }

    private static ReadOnlyMemory<byte> Trimmed(ReadOnlyMemory<byte> line)
    {
        int start = 0;
        while (start < line.Length && IsSpace(line.Span[start]))
        {
            start++;
        }

        int end = Math.Min(line.Length, start + LongestHeading);
        while (end > start && IsSpace(line.Span[end - 1]))
        {
            end--;
        }

        return line[start..end];
    }

    private static bool IsSpace(byte value) => value is (byte)' ' or (>= (byte)'\t' and <= (byte)'\r');
}
