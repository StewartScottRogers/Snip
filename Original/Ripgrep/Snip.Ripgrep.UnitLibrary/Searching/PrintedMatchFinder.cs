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

    private readonly Lazy<bool> matchesEmptyAnywhere = new(() => matcher.MatchesEmptyAnywhere);

    /// <summary>The matches in one line that was searched by itself.</summary>
    /// <param name="line">The line, with its terminator when it has one.</param>
    /// <param name="followsText">Whether ripgrep's buffer holds text before the line, which its matcher then sees.</param>
    public List<PrintedMatch> FindInLine(byte[] line, bool followsText)
    {
        // No match sees the terminator.
        int length = line.Length - printer.LineEndingLength(line);
        if (!followsText || !SeesBefore(line))
        {
            return Find(line.AsMemory(0, length), 0, line.Length, template);
        }

        // Of what is before the line only the end of the line before it is put there, which is all that ^, \A and \b look at.
        byte[] window = [printer.LineTerminator, .. line.AsSpan(0, length)];
        return Find(window, 1, line.Length + 1, template);
    }

    // A word boundary reads past stray continuation bytes at the start of a line to the end of the line before them.
    private bool SeesBefore(byte[] line) => matcher.SeesPrecedingText || line.AsSpan().IndexOfAnyExceptInRange((byte)0x80, (byte)0xBF) != 0;

    /// <summary>
    /// The matches in a line ripgrep reported without looking for matches in it, looked for once and no further ahead than ripgrep does.
    /// </summary>
    /// <param name="text">The text searched as a whole.</param>
    /// <param name="lines">Where the line is in it.</param>
    public List<PrintedMatch> FindNearLine(ReadOnlyMemory<byte> text, Range lines)
    {
        int start = lines.Start.Value;
        int end = lines.End.Value;
        int from = LookBehindStart(text.Span, start);
        return Find(text[from..Math.Min(text.Length, end + LookAhead)], start - from, end - from, template);
    }

    /// <summary>The matches that start in lines of a text that was searched as a whole.</summary>
    /// <param name="text">The text.</param>
    /// <param name="lines">Where the lines are in it.</param>
    public List<PrintedMatch> FindInText(ReadOnlyMemory<byte> text, Range lines)
    {
        int start = lines.Start.Value;
        int end = lines.End.Value;
        int from = LookBehindStart(text.Span, start);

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

    // ripgrep's engine searches bytes, and so finds an empty match between those of one character, where no character of a .NET string ends.
    private void AddEmptyMatchesInsideCharacters(List<PrintedMatch> found, int[]? offsets, int start, int end, ReplacementTemplate? replacement)
    {
        if (offsets is null || !matchesEmptyAnywhere.Value)
        {
            return;
        }

        found.AddRange(EmptyMatchesAt(PlacesBetweenMatches(found, offsets, start, end), replacement));
        found.Sort((first, second) => first.Start.CompareTo(second.Start));
    }

    private static List<PrintedMatch> EmptyMatchesAt(List<int> places, ReplacementTemplate? replacement) =>
        places.ConvertAll(place => new PrintedMatch(place, place, replacement?.Expand(_ => [])));

    // The places inside a character of the line, counted from its start, that no match found covers. Both are in ascending order.
    private static List<int> PlacesBetweenMatches(List<PrintedMatch> found, int[] offsets, int start, int end)
    {
        List<int> places = [];
        int next = 0;
        foreach (int place in PlacesInLine(offsets, start, end))
        {
            next = FirstEndingAfter(found, next, place);
            if (next == found.Count || found[next].Start >= place)
            {
                places.Add(place);
            }
        }

        return places;
    }

    private static int FirstEndingAfter(List<PrintedMatch> found, int from, int place)
    {
        while (from < found.Count && found[from].End <= place)
        {
            from++;
        }

        return from;
    }

    // The places inside a character of the line, counted from its start.
    private static IEnumerable<int> PlacesInLine(int[] offsets, int start, int end) =>
        PlacesInsideCharacters(offsets).Select(place => place - start).Where(place => (uint)place < (uint)(end - start));

    // The bytes of each character after its first. The two halves of a surrogate pair start at one byte, so the first of them holds none.
    private static IEnumerable<int> PlacesInsideCharacters(int[] offsets) =>
        offsets.Zip(offsets.Skip(1)).SelectMany(pair => Enumerable.Range(pair.First + 1, Math.Max(0, pair.Second - pair.First - 1)));

    private static int LookBehindStart(ReadOnlySpan<byte> text, int start)
    {
        int from = Math.Max(0, start - LookBehind);
        while (from < start && IsContinuation(text[from]))
        {
            from++;
        }

        return from;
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

        AddEmptyMatchesInsideCharacters(found, offsets, start, end, replacement);
        return found;

        Range BytesOf(MatchSpan span) =>
            offsets is null ? span.Index..(span.Index + span.Length) : offsets[span.Index]..offsets[span.Index + span.Length];
    }
}
