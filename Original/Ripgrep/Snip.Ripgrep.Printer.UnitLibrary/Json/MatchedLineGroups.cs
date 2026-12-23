using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.Json;

/// <summary>Splits the lines the searcher hands over together under <c>-U</c> as ripgrep's JSON printer does: only lines that one match crosses stay in one message.</summary>
internal static class MatchedLineGroups
{
    /// <summary>Splits the lines.</summary>
    /// <param name="block">The lines and their matches.</param>
    /// <param name="terminator">The byte that ends a line.</param>
    /// <returns>Each group, with its own line number, offset and matches.</returns>
    public static IReadOnlyList<SearchedLine> Split(SearchedLine block, byte terminator)
    {
        List<SearchedLine> groups = [];
        int start = 0;
        int firstMatch = 0;
        long lineNumber = block.LineNumber;
        while (start < block.Bytes.Length)
        {
            (int end, int nextMatch, int lines) = GroupFrom(block, terminator, start, firstMatch);
            groups.Add(new SearchedLine(lineNumber, block.AbsoluteOffset + start, block.Bytes[start..end], MatchesFrom(block, firstMatch, nextMatch, start)));
            firstMatch = nextMatch;
            start = end;
            lineNumber += lines;
        }

        return groups;
    }

    /// <summary>Where the group that starts at a line ends, which match is the first after it, and how many lines it holds.</summary>
    private static (int End, int NextMatch, int Lines) GroupFrom(SearchedLine block, byte terminator, int start, int firstMatch)
    {
        int end = start;
        int nextMatch = firstMatch;
        int lines = 0;
        do
        {
            end = LineEnd(block.Bytes, terminator, end);
            lines++;
            while (nextMatch < block.Matches.Count && block.Matches[nextMatch].Start < end)
            {
                nextMatch++;
            }
        }
        while (nextMatch > firstMatch && block.Matches[nextMatch - 1].End > end);

        return (end, nextMatch, lines);
    }

    private static int LineEnd(byte[] bytes, byte terminator, int start)
    {
        int found = Array.IndexOf(bytes, terminator, start);
        return found < 0 ? bytes.Length : found + 1;
    }

    private static MatchSpan[] MatchesFrom(SearchedLine block, int first, int next, int start)
    {
        MatchSpan[] matches = new MatchSpan[next - first];
        for (int index = first; index < next; index++)
        {
            MatchSpan match = block.Matches[index];
            matches[index - first] = match with { Start = match.Start - start, End = match.End - start };
        }

        return matches;
    }
}
