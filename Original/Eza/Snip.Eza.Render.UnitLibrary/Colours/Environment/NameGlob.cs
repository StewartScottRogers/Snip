namespace Snip.Eza.Render.Colours.Environment;

/// <summary>The glob key of an <c>LS_COLORS</c> or <c>EZA_COLORS</c> entry (<c>*.txt</c>, <c>Vagrantfile</c>), matched against a file's name as eza 0.23.5 matches it.</summary>
/// <remarks>
/// Measured on the pinned binary. The match is against the name alone, case-sensitively (<c>*.txt</c> misses <c>c.TXT</c>) and
/// with no special case for a leading dot (<c>*</c> matches <c>.hid</c>). <c>?</c> is any one character and <c>*</c> any run of
/// characters. <c>[...]</c> is a set of characters and ranges (<c>[a-c]</c>), <c>[!...]</c> its complement; the character after
/// <c>[</c> or <c>[!</c> always belongs to the set, so <c>[]]</c> is a <c>]</c> and <c>[[]</c> a <c>[</c>; a <c>-</c> first or last is
/// itself, a reversed range (<c>[z-a]</c>) matches nothing and <c>^</c> is an ordinary character. <c>**</c> is allowed only as a
/// whole path component (<c>**</c>, <c>**/a.txt</c>) and there matches any run of components. There is no escape character
/// and no <c>{a,b}</c>. A pattern that breaks these rules (<c>[a</c>, <c>[!]</c>, <c>\[a</c>, <c>a**</c>, <c>***</c>) is no glob, and
/// eza ignores its entry.
/// </remarks>
public sealed class NameGlob
{
    private readonly GlobToken[] tokens;

    private NameGlob(GlobToken[] tokens) => this.tokens = tokens;

    private enum GlobTokenKind
    {
        Literal,
        AnyCharacter,
        AnySequence,
        AnyComponents,
        CharacterSet,
    }

    /// <summary>Reads a glob, or returns <see langword="null"/> when the pattern is not one eza accepts.</summary>
    /// <param name="pattern">The key half of the entry.</param>
    /// <returns>The glob, or <see langword="null"/>.</returns>
    public static NameGlob? TryParse(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        List<GlobToken> tokens = [];
        int index = 0;
        while (index < pattern.Length)
        {
            GlobToken? token = pattern[index] switch
            {
                '?' => ReadSingle(GlobTokenKind.AnyCharacter, '?', ref index),
                '*' => ReadStars(pattern, ref index),
                '[' => ReadCharacterSet(pattern, ref index),
                _ => ReadSingle(GlobTokenKind.Literal, pattern[index], ref index),
            };
            if (token is null)
            {
                return null;
            }

            tokens.Add(token);
        }

        return new NameGlob([.. tokens]);
    }

    /// <summary>Returns whether the glob matches the whole of <paramref name="fileName"/>.</summary>
    /// <param name="fileName">The file's name, without its directory.</param>
    /// <returns><see langword="true"/> when it matches.</returns>
    public bool IsMatch(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return MatchesFrom(0, fileName, 0);
    }

    private static GlobToken ReadSingle(GlobTokenKind kind, char character, ref int index)
    {
        index++;
        return new GlobToken(kind, character, false, []);
    }

    private static GlobToken? ReadStars(string pattern, ref int index)
    {
        int start = index;
        int end = start;
        while (end < pattern.Length && pattern[end] == '*')
        {
            end++;
        }

        index = end;
        return (end - start) switch
        {
            1 => new GlobToken(GlobTokenKind.AnySequence, '*', false, []),
            2 => ReadAnyComponents(pattern, start, ref index),
            _ => null,
        };
    }

    private static GlobToken? ReadAnyComponents(string pattern, int start, ref int index)
    {
        bool startsComponent = start == 0 || pattern[start - 1] == '/';
        bool endsComponent = index == pattern.Length || pattern[index] == '/';
        if (!startsComponent || !endsComponent)
        {
            return null;
        }

        index = Math.Min(index + 1, pattern.Length);
        return new GlobToken(GlobTokenKind.AnyComponents, '*', false, []);
    }

    private static GlobToken? ReadCharacterSet(string pattern, ref int index)
    {
        bool negated = index + 1 < pattern.Length && pattern[index + 1] == '!';
        int first = index + (negated ? 2 : 1);
        int close = first + 2 <= pattern.Length ? pattern.IndexOf(']', first + 1) : -1;
        if (close < 0)
        {
            return null;
        }

        index = close + 1;
        return new GlobToken(GlobTokenKind.CharacterSet, '[', negated, ReadRanges(pattern[first..close]));
    }

    private static (char Low, char High)[] ReadRanges(string specifiers)
    {
        List<(char Low, char High)> ranges = [];
        int index = 0;
        while (index < specifiers.Length)
        {
            bool isRange = index + 2 < specifiers.Length && specifiers[index + 1] == '-';
            ranges.Add(isRange ? (specifiers[index], specifiers[index + 2]) : (specifiers[index], specifiers[index]));
            index += isRange ? 3 : 1;
        }

        return [.. ranges];
    }

    private bool MatchesFrom(int tokenIndex, string name, int nameIndex)
    {
        if (tokenIndex == tokens.Length)
        {
            return nameIndex == name.Length;
        }

        GlobToken token = tokens[tokenIndex];
        return token.Kind switch
        {
            GlobTokenKind.AnySequence => MatchesAfterAnySequence(tokenIndex, name, nameIndex),
            GlobTokenKind.AnyComponents => MatchesAfterAnyComponents(tokenIndex, name, nameIndex),
            _ => nameIndex < name.Length && token.Matches(name[nameIndex]) && MatchesFrom(tokenIndex + 1, name, nameIndex + 1),
        };
    }

    private bool MatchesAfterAnySequence(int tokenIndex, string name, int nameIndex)
    {
        for (int next = nameIndex; next <= name.Length; next++)
        {
            if (MatchesFrom(tokenIndex + 1, name, next))
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesAfterAnyComponents(int tokenIndex, string name, int nameIndex)
    {
        if (tokenIndex + 1 == tokens.Length)
        {
            return true;
        }

        for (int next = nameIndex; next <= name.Length; next++)
        {
            bool startsComponent = next == nameIndex || name[next - 1] == '/';
            if (startsComponent && MatchesFrom(tokenIndex + 1, name, next))
            {
                return true;
            }
        }

        return false;
    }

    private sealed record GlobToken(GlobTokenKind Kind, char Character, bool Negated, (char Low, char High)[] Ranges)
    {
        public bool Matches(char character) => Kind switch
        {
            GlobTokenKind.Literal => character == Character,
            GlobTokenKind.CharacterSet => Ranges.Any(range => character >= range.Low && character <= range.High) != Negated,
            _ => true,
        };
    }
}
