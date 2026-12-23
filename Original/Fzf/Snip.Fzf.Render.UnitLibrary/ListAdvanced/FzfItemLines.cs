using System.Text;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// fzf 0.76.0's <c>Chars.Lines</c> (<c>src/util/chars.go</c>, MIT): the lines a result's text is drawn on, cut after each
/// line feed and, when wrapping, where the text passes the columns there are. Each line keeps its line feed, so the lines
/// join up to the whole text.
/// </summary>
internal static class FzfItemLines
{
    private static readonly Rune LineFeed = new('\n');
    private static readonly Rune CarriageReturn = new('\r');
    private static readonly Rune LineFeedSign = new('␊');
    private static readonly Rune CarriageReturnSign = new('␍');

    /// <summary>The first lines of <paramref name="runes"/>, at most <paramref name="atMost"/>, and whether there are more.</summary>
    /// <param name="runes">The text.</param>
    /// <param name="wrapColumns">The columns a wrapped line has, the wrap sign's included.</param>
    /// <param name="atMost">The most lines to give, at least 1.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The lines.</returns>
    public static (IReadOnlyList<FzfRuneRange> Lines, bool Overflows) Of(Rune[] runes, int wrapColumns, int atMost, FzfAdvancedListSettings settings)
    {
        (List<FzfRuneRange> lines, bool overflows) = settings.MultiLine ? AtLineFeeds(runes, atMost) : ([new FzfRuneRange(0, runes.Length)], false);
        if (!settings.Wrap)
        {
            return (lines, overflows);
        }

        Rune[] shown = Shown(runes);
        List<FzfRuneRange> wrapped = [];
        foreach (FzfRuneRange piece in lines.SelectMany(line => Wrapped(runes, shown, line, wrapColumns, settings)))
        {
            if (wrapped.Count >= atMost)
            {
                return (wrapped, true);
            }

            wrapped.Add(piece);
        }

        return (wrapped, overflows);
    }

    /// <summary>Whether <paramref name="line"/> ends in a line feed.</summary>
    public static bool EndsInLineFeed(Rune[] runes, FzfRuneRange line) => line.End > line.Start && runes[line.End - 1] == LineFeed;

    /// <summary>Whether <paramref name="rune"/> is a line feed or a carriage return, which fzf draws as a dim sign of one column.</summary>
    public static bool IsLineBreak(Rune rune) => rune == LineFeed || rune == CarriageReturn;

    /// <summary>The text with <c>␊</c> for each line feed and <c>␍</c> for each carriage return, as fzf draws and measures them.</summary>
    public static Rune[] Shown(Rune[] runes) =>
        [.. runes.Select(rune => rune == LineFeed ? LineFeedSign : rune == CarriageReturn ? CarriageReturnSign : rune)];

    private static (List<FzfRuneRange> Lines, bool Overflows) AtLineFeeds(Rune[] runes, int atMost)
    {
        List<FzfRuneRange> lines = [];
        int start = 0;
        for (int index = 0; index < runes.Length; index++)
        {
            if (runes[index] != LineFeed)
            {
                continue;
            }

            lines.Add(new FzfRuneRange(start, index + 1));
            start = index + 1;
            if (lines.Count >= atMost)
            {
                return (lines, true);
            }
        }

        lines.Add(new FzfRuneRange(start, runes.Length));
        return (lines, false);
    }

    private static IEnumerable<FzfRuneRange> Wrapped(Rune[] runes, Rune[] shown, FzfRuneRange line, int columns, FzfAdvancedListSettings settings)
    {
        int textEnd = EndsInLineFeed(runes, line) ? line.End - 1 : line.End;
        string text = string.Concat(shown[line.Start..textEnd]);
        int position = 0;
        int start = line.Start;
        int width = columns;
        while (true)
        {
            int overflow = FzfRowText.OverflowIndex(text, position, settings.List.Tabstop, width);
            if (overflow < 0)
            {
                break;
            }

            // A character wider than the line still takes a line of its own.
            int taken = Math.Max(1, overflow);
            taken = settings.WrapAtWords ? WordBreak(runes.AsSpan(start, taken)) : taken;
            yield return new FzfRuneRange(start, start + taken);
            position += Utf16LengthOf(shown.AsSpan(start, taken));
            start += taken;
            width = columns - settings.WrapSignWidth;
        }

        yield return new FzfRuneRange(start, line.End);
    }

    private static int Utf16LengthOf(ReadOnlySpan<Rune> runes)
    {
        int length = 0;
        foreach (Rune rune in runes)
        {
            length += rune.Utf16SequenceLength;
        }

        return length;
    }

    /// <summary>The runes up to and with the last space or tab, or all of them when there is none.</summary>
    private static int WordBreak(ReadOnlySpan<Rune> runes)
    {
        int blank = runes.LastIndexOfAny(new Rune(' '), new Rune('\t'));
        return blank < 0 ? runes.Length : blank + 1;
    }
}
