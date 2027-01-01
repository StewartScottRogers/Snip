using System.Text;

namespace Snip.Diff;

/// <summary>
/// A pattern of <c>-x</c>, or the file of <c>-X</c> that holds some. diff matches it with the case rule in force where the option
/// stands: <c>--ignore-file-name-case</c> given after it does not change it.
/// </summary>
/// <param name="Text">The pattern, or the file's path.</param>
/// <param name="IgnoreCase">Whether letters match in either case.</param>
internal readonly record struct ExcludePattern(string Text, bool IgnoreCase)
{
    /// <summary>A pattern that matches letters in their own case.</summary>
    /// <param name="text">The pattern.</param>
    public static implicit operator ExcludePattern(string text) => new(text, false);
}

/// <summary>
/// The names <c>-x</c> and <c>-X</c> keep out of a directory comparison: C's <c>fnmatch</c> on a name alone, with <c>*</c>,
/// <c>?</c>, <c>[...]</c> and a backslash. In a locale that is not UTF-8 a character is a byte.
/// </summary>
internal sealed class ExcludedNames
{
    private static readonly Dictionary<string, Func<char, bool>> Classes = new()
    {
        ["alnum"] = char.IsLetterOrDigit,
        ["alpha"] = char.IsLetter,
        ["blank"] = character => character is ' ' or '\t',
        ["cntrl"] = char.IsControl,
        ["digit"] = char.IsAsciiDigit,
        ["graph"] = character => !char.IsControl(character) && !char.IsWhiteSpace(character),
        ["lower"] = char.IsLower,
        ["print"] = character => !char.IsControl(character),
        ["punct"] = character => char.IsPunctuation(character) || char.IsSymbol(character),
        ["space"] = char.IsWhiteSpace,
        ["upper"] = char.IsUpper,
        ["xdigit"] = char.IsAsciiHexDigit,
    };

    private readonly bool utf8;
    private readonly ExcludePattern[] patterns;

    public ExcludedNames(IEnumerable<ExcludePattern> patterns, bool utf8)
    {
        this.utf8 = utf8;
        this.patterns = [.. patterns.Select(pattern => pattern with { Text = Characters(pattern.Text, pattern.IgnoreCase) })];
    }

    /// <summary>Tells whether a pattern matches a name.</summary>
    /// <param name="name">The name, with no directory.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    public bool Excludes(string name)
    {
        string asIs = Characters(name, ignoreCase: false);
        string lowered = Characters(name, ignoreCase: true);
        return patterns.Any(pattern => Matches(pattern.Text, pattern.IgnoreCase ? lowered : asIs));
    }

    private string Characters(string text, bool ignoreCase)
    {
        string characters = utf8 ? text : Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));
        return ignoreCase ? characters.ToLowerInvariant() : characters;
    }

    // Each * is tried at every length in turn, only the latest one again, so the time is bounded by the two lengths multiplied.
    private static bool Matches(string pattern, string name)
    {
        int at = 0;
        int read = 0;
        int star = -1;
        int starRead = 0;
        while (read < name.Length)
        {
            if (IsStar(pattern, at))
            {
                star = ++at;
                starRead = read;
            }
            else if (MatchesOne(pattern, ref at, name[read]))
            {
                read++;
            }
            else if (star >= 0)
            {
                at = star;
                read = ++starRead;
            }
            else
            {
                return false;
            }
        }

        return pattern.AsSpan(at).Trim('*').IsEmpty;
    }

    private static bool IsStar(string pattern, int at) => at < pattern.Length && pattern[at] == '*';

    // Matches one character at a place in the pattern, and moves past what matched it.
    private static bool MatchesOne(string pattern, ref int at, char character)
    {
        if (at == pattern.Length)
        {
            return false;
        }

        int next = at;
        bool matches = pattern[next] switch
        {
            '?' => true,
            '[' => MatchesSet(pattern, ref next, character),
            '\\' => MatchesEscaped(pattern, ref next, character),
            char literal => literal == character,
        };
        if (matches)
        {
            at = next + 1;
        }

        return matches;
    }

    // A backslash at the end matches nothing.
    private static bool MatchesEscaped(string pattern, ref int at, char character) =>
        ++at < pattern.Length && pattern[at] == character;

    // [...], ending at the ] that closes it; a [ that none closes is itself.
    private static bool MatchesSet(string pattern, ref int at, char character)
    {
        bool negated = IsNegation(pattern, at + 1);
        int close = ClosingBracket(pattern, at + (negated ? 2 : 1), character, out bool found);
        if (close < 0)
        {
            return character == '[';
        }

        at = close;
        return found != negated;
    }

    private static bool IsNegation(string pattern, int index) => index < pattern.Length && pattern[index] is '!' or '^';

    // Where the set ends, or -1, and whether it holds the character. A ] that comes first is a member.
    private static int ClosingBracket(string pattern, int first, char character, out bool found)
    {
        found = false;
        for (int index = first; index < pattern.Length; index++)
        {
            if (pattern[index] == ']' && index > first)
            {
                return index;
            }

            found |= MatchesMember(pattern, ref index, character);
        }

        return -1;
    }

    // A class such as [:digit:], a range or one character, ending at its last character.
    private static bool MatchesMember(string pattern, ref int index, char character)
    {
        if (ClassAt(pattern, index) is { } named)
        {
            index += named.Length - 1;
            return named.Holds(character);
        }

        char low = Member(pattern, ref index);
        if (!StartsRange(pattern, index))
        {
            return character == low;
        }

        index += 2;
        char high = Member(pattern, ref index);
        return character >= low && character <= high;
    }

    private static bool StartsRange(string pattern, int index) =>
        index + 2 < pattern.Length && pattern[index + 1] == '-' && pattern[index + 2] != ']';

    private static char Member(string pattern, ref int index)
    {
        if (pattern[index] == '\\' && index + 1 < pattern.Length)
        {
            index++;
        }

        return pattern[index];
    }

    private static (int Length, Func<char, bool> Holds)? ClassAt(string pattern, int index)
    {
        if (!pattern.AsSpan(index).StartsWith("[:", StringComparison.Ordinal))
        {
            return null;
        }

        int end = pattern.IndexOf(":]", index + 2, StringComparison.Ordinal);
        return end >= 0 && Classes.TryGetValue(pattern[(index + 2)..end], out Func<char, bool>? holds) ? (end + 2 - index, holds) : null;
    }
}
