using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Printer.Standard;
using MatchSpan = Snip.Ripgrep.Matcher.MatchSpan;
using PrintedMatch = Snip.Ripgrep.Printer.Standard.MatchSpan;

namespace Snip.Ripgrep.Searching;

/// <summary>Finds each match in the lines the searcher reports, and what <c>-r</c> prints for it.</summary>
/// <param name="matcher">Finds the matches.</param>
/// <param name="template">The <c>-r</c> value; null for none.</param>
/// <param name="printer">The printer options, which tell how lines end.</param>
internal sealed class PrintedMatchFinder(RipgrepMatcher matcher, ReplacementTemplate? template, StandardPrinterOptions printer)
{
    /// <summary>How far past its lines ripgrep lets a match look ahead when it finds it again.</summary>
    private const int LookAhead = 128;

    /// <summary>How many times further to look when that finds nothing.</summary>
    private const int Growth = 8;

    /// <summary>How far before its lines a match may look behind; PCRE2 allows no more than 255 characters.</summary>
    private const int LookBehind = 1024;

    /// <summary>The matches in one line that was searched by itself.</summary>
    /// <param name="line">The line, with its terminator when it has one.</param>
    public List<PrintedMatch> FindInLine(byte[] line)
    {
        // No match sees the terminator.
        int length = line.Length - printer.LineEndingLength(line);
        return Find(line.AsMemory(0, length), 0, line.Length, template);
    }

    /// <summary>The matches that start in lines of a text that was searched as a whole.</summary>
    /// <param name="text">The text.</param>
    /// <param name="lines">Where the lines are in it.</param>
    public List<PrintedMatch> FindInText(ReadOnlyMemory<byte> text, Range lines)
    {
        int start = lines.Start.Value;
        int end = lines.End.Value;
        int from = Math.Max(0, start - LookBehind);
        while (from < start && IsContinuation(text.Span[from]))
        {
            from++;
        }

        // As in ripgrep, a match that looks further ahead is found all the same, but is then not replaced. The text grows step by
        // step, so that many such matches do not each read all of the file.
        ReplacementTemplate? replacement = template;
        for (long ahead = LookAhead; text.Length - end >= ahead; ahead *= Growth)
        {
            List<PrintedMatch> found = Find(text[from..(end + (int)ahead)], start - from, end - from, replacement);
            if (found.Count > 0)
            {
                return found;
            }

            replacement = null;
        }

        return Find(text[from..], start - from, end - from, replacement);
    }

    private static bool IsContinuation(byte value) => (value & 0xC0) == 0x80;

    private List<PrintedMatch> Find(ReadOnlyMemory<byte> window, int start, int end, ReplacementTemplate? replacement)
    {
        SearchedText text = SearchedText.Decode(window.Span);

        // Where every character is one byte, no map is needed.
        int[]? offsets = text.Characters.Length == window.Length ? null : ByteOffsets.Map(window.Span, text.Characters.Length);
        int first = offsets is null ? start : Math.Max(0, Array.FindIndex(offsets, offset => offset >= start));
        List<PrintedMatch> found = [];
        foreach (CapturedMatch match in matcher.FindCapturesFrom(text, first))
        {
            Range place = BytesOf(match.Span);
            if (place.Start.Value >= end)
            {
                break;
            }

            byte[]? replacing = replacement?.Expand(name => match.FindGroup(name) is MatchSpan group ? window[BytesOf(group)].ToArray() : []);
            found.Add(new PrintedMatch(place.Start.Value - start, Math.Min(place.End.Value, end) - start, replacing));
        }

        return found;

        Range BytesOf(MatchSpan span) =>
            offsets is null ? span.Index..(span.Index + span.Length) : offsets[span.Index]..offsets[span.Index + span.Length];
    }
}
