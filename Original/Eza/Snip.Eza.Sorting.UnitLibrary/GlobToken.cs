namespace Snip.Eza.Sorting;

/// <summary>One element of an <see cref="IgnoreGlob"/>: a literal character, <c>?</c>, <c>*</c> or a bracketed set.</summary>
internal sealed class GlobToken
{
    private readonly List<(char Low, char High)> _ranges = [];

    private GlobToken(bool isStar, bool matchesAny, bool negated)
    {
        IsStar = isStar;
        MatchesAny = matchesAny;
        Negated = negated;
    }

    /// <summary>Gets a value indicating whether the token is <c>*</c>.</summary>
    public bool IsStar { get; }

    private bool MatchesAny { get; }

    private bool Negated { get; }

    /// <summary>Splits a pattern into tokens.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The tokens.</returns>
    public static IReadOnlyList<GlobToken> Tokenize(string pattern)
    {
        List<GlobToken> tokens = [];
        int index = 0;
        while (index < pattern.Length)
        {
            tokens.Add(ReadToken(pattern, ref index));
        }

        return tokens;
    }

    /// <summary>Returns whether this (non-star) token matches one character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>True when it matches.</returns>
    public bool Matches(char character) =>
        MatchesAny || (_ranges.Exists(range => character >= range.Low && character <= range.High) != Negated);

    private static GlobToken ReadToken(string pattern, ref int index)
    {
        char character = pattern[index++];
        if (character == '[')
        {
            return TryReadSet(pattern, ref index) ?? Literal('[');
        }

        return character == '\\' && index < pattern.Length ? Literal(pattern[index++]) : ReadWildcardOrLiteral(character);
    }

    private static GlobToken ReadWildcardOrLiteral(char character) => character switch
    {
        '*' => new GlobToken(isStar: true, matchesAny: false, negated: false),
        '?' => new GlobToken(isStar: false, matchesAny: true, negated: false),
        _ => Literal(character),
    };

    private static GlobToken Literal(char character)
    {
        GlobToken token = new(isStar: false, matchesAny: false, negated: false);
        token._ranges.Add((character, character));
        return token;
    }

    private static GlobToken? TryReadSet(string pattern, ref int index)
    {
        bool negated = index < pattern.Length && pattern[index] == '!';
        GlobToken token = new(isStar: false, matchesAny: false, negated);
        int close = token.ReadSetMembers(pattern, index + (negated ? 1 : 0));
        if (close < 0)
        {
            return null;
        }

        index = close + 1;
        return token;
    }

    private int ReadSetMembers(string pattern, int first)
    {
        int cursor = first;
        while (cursor < pattern.Length && (pattern[cursor] != ']' || cursor == first))
        {
            cursor = ReadSetMember(pattern, cursor);
        }

        return cursor < pattern.Length ? cursor : -1;
    }

    private int ReadSetMember(string pattern, int cursor)
    {
        char low = pattern[cursor];
        bool isRange = cursor + 2 < pattern.Length && pattern[cursor + 1] == '-' && pattern[cursor + 2] != ']';
        char high = isRange ? pattern[cursor + 2] : low;
        _ranges.Add((low, high));
        return cursor + (isRange ? 3 : 1);
    }
}
