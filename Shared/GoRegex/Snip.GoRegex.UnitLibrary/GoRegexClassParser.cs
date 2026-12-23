namespace Snip.GoRegex;

/// <summary>Go's <c>parseClass</c>, <c>parseUnicodeClass</c>, <c>parsePerlClassEscape</c> and <c>parseNamedClass</c>: the classes that match one code point.</summary>
internal static class GoRegexClassParser
{
    /// <summary>Parses a <c>\p</c> or <c>\P</c> class, as <c>\pL</c>, <c>\p{Greek}</c> or <c>\P{^Lu}</c>, if one starts at the position.</summary>
    /// <param name="text">The whole pattern.</param>
    /// <param name="position">The backslash's index; on success, the index after the class.</param>
    /// <param name="fold">Whether <c>(?i)</c> is in effect.</param>
    /// <param name="version">The Go release, which decides the script names.</param>
    /// <param name="set">The class.</param>
    /// <returns><see langword="true"/> when a <c>\p</c> or <c>\P</c> class starts there.</returns>
    /// <exception cref="GoRegexSyntaxException">The class names nothing Go knows.</exception>
    public static bool TryUnicodeClass(string text, ref int position, bool fold, GoRegexVersion version, out GoRegexRuneSet set)
    {
        set = GoRegexRuneSet.Empty;
        if (!StartsUnicodeClass(text, position))
        {
            return false;
        }

        (string sequence, string name) = UnicodeClassName(text, position);
        bool caretNegated = name.StartsWith('^');
        set = Signed(UnicodeTable(version, sequence, caretNegated ? name[1..] : name), (text[position + 1] == 'P') ^ caretNegated, fold);
        position += sequence.Length;
        return true;
    }

    private static bool StartsUnicodeClass(string text, int position) =>
        text.Length - position >= 2 && text[position] == '\\' && (text[position + 1] == 'p' || text[position + 1] == 'P');

    private static GoRegexRuneSet UnicodeTable(GoRegexVersion version, string sequence, string name) =>
        GoRegexUnicodeClasses.TryFind(name, version, out GoRegexRuneSet table) ? table : throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidCharacterRange, sequence);

    /// <summary>Parses a Perl class escape, <c>\d \D \s \S \w \W</c>, if one starts at the position.</summary>
    /// <param name="text">The whole pattern.</param>
    /// <param name="position">The backslash's index; on success, the index after the escape.</param>
    /// <param name="fold">Whether <c>(?i)</c> is in effect.</param>
    /// <param name="set">The class.</param>
    /// <returns><see langword="true"/> when a Perl class escape starts there.</returns>
    public static bool TryPerlClass(string text, ref int position, bool fold, out GoRegexRuneSet set)
    {
        set = GoRegexRuneSet.Empty;
        if (text.Length - position < 2 || text[position] != '\\' || !GoRegexNamedClasses.TryPerl(text[position + 1], out GoRegexRuneSet table, out bool negated))
        {
            return false;
        }

        set = Signed(table, negated, fold);
        position += 2;
        return true;
    }

    /// <summary>Parses a bracketed class, as <c>[a-z]</c>, <c>[^\d]</c> or <c>[[:alpha:]_]</c>.</summary>
    /// <param name="text">The whole pattern.</param>
    /// <param name="position">The <c>[</c>'s index; on return, the index after the <c>]</c>.</param>
    /// <param name="fold">Whether <c>(?i)</c> is in effect.</param>
    /// <param name="version">The Go release, which decides the script names.</param>
    /// <returns>The class.</returns>
    /// <exception cref="GoRegexSyntaxException">The class is not closed or holds something Go refuses.</exception>
    public static GoRegexRuneSet ParseBracket(string text, ref int position, bool fold, GoRegexVersion version)
    {
        int start = position;
        int index = start + 1;
        bool negated = index < text.Length && text[index] == '^';
        index += negated ? 1 : 0;
        List<(int Lo, int Hi)> ranges = [];
        bool first = true;
        while (index >= text.Length || text[index] != ']' || first)
        {
            first = false;
            ranges.AddRange(ParseItem(text, ref index, start, fold, version).Ranges);
        }

        position = index + 1;
        GoRegexRuneSet set = GoRegexRuneSet.Of(ranges);
        return negated ? set.Negate() : set;
    }

    private static GoRegexRuneSet ParseItem(string text, ref int index, int classStart, bool fold, GoRegexVersion version)
    {
        if (TryPosixClass(text, ref index, fold, out GoRegexRuneSet set)
            || TryUnicodeClass(text, ref index, fold, version, out set)
            || TryPerlClass(text, ref index, fold, out set))
        {
            return set;
        }

        return ParseRange(text, ref index, classStart, fold);
    }

    private static bool TryPosixClass(string text, ref int index, bool fold, out GoRegexRuneSet set)
    {
        set = GoRegexRuneSet.Empty;
        int end = text.Length - index > 2 && text[index] == '[' && text[index + 1] == ':'
            ? text.IndexOf(":]", index + 2, StringComparison.Ordinal)
            : -1;
        if (end < 0)
        {
            return false;
        }

        string bracketed = text[index..(end + 2)];
        if (!GoRegexNamedClasses.TryPosix(bracketed, out GoRegexRuneSet table, out bool negated))
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidCharacterRange, bracketed);
        }

        set = Signed(table, negated, fold);
        index = end + 2;
        return true;
    }

    private static GoRegexRuneSet ParseRange(string text, ref int index, int classStart, bool fold)
    {
        int rangeStart = index;
        int lo = ParseClassCharacter(text, ref index, classStart);
        int hi = lo;
        if (text.Length - index >= 2 && text[index] == '-' && text[index + 1] != ']')
        {
            index++;
            hi = ParseClassCharacter(text, ref index, classStart);
            if (hi < lo)
            {
                throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidCharacterRange, text[rangeStart..index]);
            }
        }

        GoRegexRuneSet range = GoRegexRuneSet.Of([(lo, hi)]);
        return fold ? range.Fold() : range;
    }

    private static int ParseClassCharacter(string text, ref int index, int classStart)
    {
        if (index >= text.Length)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.MissingBracket, text[classStart..]);
        }

        if (text[index] == '\\')
        {
            return GoRegexEscape.Parse(text, ref index);
        }

        (int rune, int length) = GoRegexEscape.NextRune(text, index);
        index += length;
        return rune;
    }

    private static (string Sequence, string Name) UnicodeClassName(string text, int position)
    {
        int nameStart = position + 2;
        (int first, int length) = GoRegexEscape.NextRune(text, nameStart);
        if (first != '{')
        {
            string single = text[position..(nameStart + length)];
            return (single, single[2..]);
        }

        int end = text.IndexOf('}', position);
        if (end < 0)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidCharacterRange, text[position..]);
        }

        return (text[position..(end + 1)], text[(nameStart + 1)..end]);
    }

    private static GoRegexRuneSet Signed(GoRegexRuneSet table, bool negated, bool fold)
    {
        GoRegexRuneSet folded = fold ? table.Fold() : table;
        return negated ? folded.Negate() : folded;
    }
}
