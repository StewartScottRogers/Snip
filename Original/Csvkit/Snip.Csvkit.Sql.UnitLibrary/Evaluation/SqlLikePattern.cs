namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The LIKE operator's matching (sqlite.org <c>lang_expr.html</c> section 5): <c>%</c> matches any run of characters,
/// <c>_</c> any one character, and any other character itself without regard to case, for ASCII letters only
/// (<c>'a' LIKE 'A'</c> is true, <c>'æ' LIKE 'Æ'</c> false). After the ESCAPE character, the next character matches
/// itself literally, still without regard to ASCII case; an ESCAPE character that ends the pattern matches nothing
/// (observed, sqlite3 3.50.4).
/// </summary>
public static class SqlLikePattern
{
    private const int AnyRun = '%';
    private const int AnyOne = '_';

    /// <summary>True when <paramref name="text"/> matches <paramref name="pattern"/>.</summary>
    /// <param name="text">The text matched.</param>
    /// <param name="pattern">The LIKE pattern.</param>
    /// <param name="escape">The ESCAPE character's code point, or null when there is none.</param>
    /// <returns>True on a match.</returns>
    public static bool IsMatch(string text, string pattern, int? escape)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);
        return new Matcher(SqlPatternCharacters.Of(text), SqlPatternCharacters.Of(pattern), escape).Run();
    }

    private static int FoldAscii(int character) => character is >= 'A' and <= 'Z' ? character + ('a' - 'A') : character;

    private sealed class Matcher(int[] text, int[] pattern, int? escape) : SqlWildcardMatcher(text, pattern)
    {
        protected override bool IsAnyRun(int patternAt) => Peek(patternAt) == AnyRun && AnyRun != escape;

        protected override bool TryMatchOne(int patternAt, int character, out int width)
        {
            int wanted = Peek(patternAt);
            bool isEscape = wanted == escape;
            width = isEscape ? 2 : 1;
            if (isEscape)
            {
                wanted = Peek(patternAt + 1);
            }

            return wanted >= 0 && (FoldAscii(wanted) == FoldAscii(character) || (wanted == AnyOne && !isEscape));
        }
    }
}
