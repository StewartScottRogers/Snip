namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The GLOB operator's matching (sqlite.org <c>lang_expr.html</c> section 5, "the Unix file globbing syntax"), case
/// sensitive: <c>*</c> matches any run of characters, <c>?</c> any one, and <c>[...]</c> one character of a set, with
/// <c>a-z</c> ranges, <c>^</c> first to negate it and <c>]</c> first to include it. Observed from sqlite3 3.50.4: a
/// <c>-</c> before the closing bracket is itself, a range whose ends are reversed matches nothing, <c>[!a]</c> is not a
/// negation, and an unclosed <c>[</c> matches nothing.
/// </summary>
public static class SqlGlobPattern
{
    /// <summary>True when <paramref name="text"/> matches <paramref name="pattern"/>.</summary>
    /// <param name="text">The text matched.</param>
    /// <param name="pattern">The GLOB pattern.</param>
    /// <returns>True on a match.</returns>
    public static bool IsMatch(string text, string pattern)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);
        return new Matcher(SqlPatternCharacters.Of(text), SqlPatternCharacters.Of(pattern)).Run();
    }

    private sealed class Matcher(int[] text, int[] pattern) : SqlWildcardMatcher(text, pattern)
    {
        protected override bool IsAnyRun(int patternAt) => Peek(patternAt) == '*';

        protected override bool TryMatchOne(int patternAt, int character, out int width)
        {
            width = 1;
            return Peek(patternAt) switch
            {
                -1 => false,
                '?' => true,
                '[' => TryMatchSet(patternAt + 1, character, out width),
                int wanted => wanted == character,
            };
        }

        // A set whose members start at pattern[start]; its width counts both brackets.
        private bool TryMatchSet(int start, int character, out int width)
        {
            bool negated = Peek(start) == '^';
            int end = ScanSet(negated ? start + 1 : start, character, out bool found);
            width = end - start + 2;
            return Peek(end) == ']' && found != negated;
        }

        // Reads members up to the closing bracket (a ] first is a member) and returns where that bracket is.
        private int ScanSet(int at, int character, out bool found)
        {
            found = false;
            for (bool first = true; Peek(at) >= 0 && (first || Peek(at) != ']'); first = false)
            {
                found |= MatchesMember(ref at, character);
            }

            return at;
        }

        // One member, a character or a range a-z, moving at past it.
        private bool MatchesMember(ref int at, int character)
        {
            bool isRange = IsRangeAt(at);
            int low = Pattern[at];
            int high = isRange ? Pattern[at + 2] : low;
            at += isRange ? 3 : 1;
            return character >= low && character <= high;
        }

        private bool IsRangeAt(int at) => Peek(at + 1) == '-' && Peek(at + 2) is not (']' or -1);
    }
}
