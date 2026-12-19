using System.Text;

namespace Snip.Fzf.Session.Editing;

/// <summary>
/// fzf's word boundaries (<c>src/terminal.go</c>), each a two-rune pattern of its regular expressions:
/// <c>wordRubout</c> <c>[^\pL\pN][\pL\pN]</c> and <c>wordNext</c> <c>[\pL\pN][^\pL\pN]|(.$)</c>, their
/// <c>--filepath-word</c> forms <c>/[^/]</c> and <c>[^/]/|(.$)</c>, the sub-word forms that add <c>[a-z][A-Z]</c>, and
/// <c>unix-word-rubout</c>'s <c>\s\S</c>, where <c>\s</c> is Go's ASCII white space only.
/// </summary>
internal static class FzfWordBoundary
{
    /// <summary>A start of a word: a rune that is not a letter or a number followed by one that is.</summary>
    public static bool AlphanumericStart(Rune previous, Rune next) => !IsAlphanumeric(previous) && IsAlphanumeric(next);

    /// <summary>An end of a word: a letter or a number followed by a rune that is neither.</summary>
    public static bool AlphanumericEnd(Rune previous, Rune next) => IsAlphanumeric(previous) && !IsAlphanumeric(next);

    /// <summary>A start of a sub-word: an ASCII lower-case letter followed by an upper-case one, or a word start.</summary>
    public static bool SubwordStart(Rune previous, Rune next) => IsCamelHump(previous, next) || AlphanumericStart(previous, next);

    /// <summary>An end of a sub-word: an ASCII lower-case letter followed by an upper-case one, or a word end.</summary>
    public static bool SubwordEnd(Rune previous, Rune next) => IsCamelHump(previous, next) || AlphanumericEnd(previous, next);

    /// <summary><c>unix-word-rubout</c>'s boundary: ASCII white space followed by anything else.</summary>
    public static bool UnixWordStart(Rune previous, Rune next) => IsGoSpace(previous) && !IsGoSpace(next);

    /// <summary>The start of a path segment: <paramref name="separator"/> followed by any other rune.</summary>
    public static Func<Rune, Rune, bool> PathSegmentStart(Rune separator) =>
        (previous, next) => previous == separator && next != separator;

    /// <summary>The end of a path segment: any rune but <paramref name="separator"/> followed by it.</summary>
    public static Func<Rune, Rune, bool> PathSegmentEnd(Rune separator) =>
        (previous, next) => previous != separator && next == separator;

    /// <summary>
    /// fzf's <c>findLastMatch</c>: where the last of the non-overlapping, left-to-right matches of
    /// <paramref name="boundary"/> in the first <paramref name="end"/> runes starts, or -1 when none does.
    /// </summary>
    public static int FindLast(IReadOnlyList<Rune> runes, int end, Func<Rune, Rune, bool> boundary)
    {
        int last = -1;
        int index = 0;
        while (index + 1 < end)
        {
            if (boundary(runes[index], runes[index + 1]))
            {
                last = index;
                index += 2;
            }
            else
            {
                index++;
            }
        }

        return last;
    }

    /// <summary>
    /// fzf's <c>findFirstMatch</c> for a <c>wordNext</c> pattern: how many runes after <paramref name="start"/> the first
    /// match of <paramref name="boundary"/> starts, the last rune (unless a line feed) matching too, or -1 when none does.
    /// </summary>
    public static int FindFirst(IReadOnlyList<Rune> runes, int start, Func<Rune, Rune, bool> boundary)
    {
        for (int index = start; index < runes.Count; index++)
        {
            bool isLast = index == runes.Count - 1;
            if (isLast ? runes[index].Value != '\n' : boundary(runes[index], runes[index + 1]))
            {
                return index - start;
            }
        }

        return -1;
    }

    private static bool IsAlphanumeric(Rune rune) => Rune.IsLetter(rune) || Rune.IsNumber(rune);

    private static bool IsCamelHump(Rune previous, Rune next) =>
        previous.Value is >= 'a' and <= 'z' && next.Value is >= 'A' and <= 'Z';

    private static bool IsGoSpace(Rune rune) => rune.Value is '\t' or '\n' or '\f' or '\r' or ' ';
}
