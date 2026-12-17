namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Applies <c>-r</c> replacements to a line and finds where each match lands in the replaced line.</summary>
internal static class LineReplacer
{
    /// <summary>Replaces each match that carries a replacement.</summary>
    /// <param name="line">The line's bytes.</param>
    /// <param name="matches">The matches in the line, in order.</param>
    /// <returns>The line to print and the ranges of its matches within it.</returns>
    public static (byte[] Bytes, IReadOnlyList<MatchSpan> Matches) Apply(byte[] line, IReadOnlyList<MatchSpan> matches)
    {
        if (!matches.Any(match => match.Replacement is not null))
        {
            return (line, matches);
        }

        List<byte> replaced = new(line.Length);
        List<MatchSpan> spans = new(matches.Count);
        int copiedTo = 0;
        foreach (MatchSpan match in matches)
        {
            replaced.AddRange(line.AsSpan(copiedTo, match.Start - copiedTo));
            byte[] printed = match.Replacement ?? line[match.Start..match.End];
            spans.Add(new MatchSpan(replaced.Count, replaced.Count + printed.Length));
            replaced.AddRange(printed);
            copiedTo = match.End;
        }

        replaced.AddRange(line.AsSpan(copiedTo));
        return ([.. replaced], spans);
    }
}
