namespace Snip.Eza.Sorting;

/// <summary>
/// One <c>-I</c>/<c>--ignore-glob</c> pattern, matched against an entry's file name as eza 0.23.5 does: case-sensitive,
/// <c>*</c> (any run, a leading dot included), <c>?</c> (one character), <c>[set]</c> with ranges and <c>[!set]</c>,
/// and <c>\</c> to take the next character literally. Braces are literal, and <c>[^set]</c> is a set holding <c>^</c>.
/// </summary>
public sealed class IgnoreGlob
{
    private readonly IReadOnlyList<GlobToken> _tokens;

    private IgnoreGlob(string pattern, IReadOnlyList<GlobToken> tokens)
    {
        Pattern = pattern;
        _tokens = tokens;
    }

    /// <summary>Gets the pattern as given.</summary>
    public string Pattern { get; }

    /// <summary>Splits an <c>-I</c> value at each <c>|</c> into its patterns, leaving out empty ones.</summary>
    /// <param name="pipeSeparatedPatterns">The option's value.</param>
    /// <returns>The patterns, in the order given.</returns>
    public static IReadOnlyList<IgnoreGlob> ParseList(string pipeSeparatedPatterns) =>
        [.. pipeSeparatedPatterns.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(Parse)];

    /// <summary>Compiles one pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The compiled pattern.</returns>
    public static IgnoreGlob Parse(string pattern) => new(pattern, GlobToken.Tokenize(pattern));

    /// <summary>Returns whether the pattern matches the whole of <paramref name="name"/>.</summary>
    /// <param name="name">A file name.</param>
    /// <returns>True when it matches.</returns>
    public bool IsMatch(string name)
    {
        int token = 0;
        int position = 0;
        int starToken = -1;
        int starPosition = 0;
        while (position < name.Length)
        {
            if (IsStarAt(token))
            {
                starToken = token++;
                starPosition = position;
            }
            else if (MatchesAt(token, name[position]))
            {
                token++;
                position++;
            }
            else if (starToken >= 0)
            {
                token = starToken + 1;
                position = ++starPosition;
            }
            else
            {
                return false;
            }
        }

        return _tokens.Skip(token).All(remaining => remaining.IsStar);
    }

    private bool IsStarAt(int token) => token < _tokens.Count && _tokens[token].IsStar;

    private bool MatchesAt(int token, char character) => token < _tokens.Count && _tokens[token].Matches(character);
}
