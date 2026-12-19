namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>Go's ASCII Perl classes (<c>\d</c>, <c>\s</c>, <c>\w</c>) and POSIX classes (<c>[:alpha:]</c>), from <c>regexp/syntax</c>'s <c>perl_groups.go</c>.</summary>
internal static class GoRegexNamedClasses
{
    private static readonly (int Lo, int Hi)[] Digit = [('0', '9')];
    private static readonly (int Lo, int Hi)[] Word = [('0', '9'), ('A', 'Z'), ('_', '_'), ('a', 'z')];

    private static readonly Dictionary<char, (int Lo, int Hi)[]> Perl = new()
    {
        ['d'] = Digit,
        ['s'] = [(0x9, 0xA), (0xC, 0xD), (' ', ' ')],
        ['w'] = Word,
    };

    private static readonly Dictionary<string, (int Lo, int Hi)[]> Posix = new(StringComparer.Ordinal)
    {
        ["alnum"] = [('0', '9'), ('A', 'Z'), ('a', 'z')],
        ["alpha"] = [('A', 'Z'), ('a', 'z')],
        ["ascii"] = [(0, 0x7F)],
        ["blank"] = [(0x9, 0x9), (' ', ' ')],
        ["cntrl"] = [(0, 0x1F), (0x7F, 0x7F)],
        ["digit"] = Digit,
        ["graph"] = [('!', '~')],
        ["lower"] = [('a', 'z')],
        ["print"] = [(' ', '~')],
        ["punct"] = [('!', '/'), (':', '@'), ('[', '`'), ('{', '~')],
        ["space"] = [(0x9, 0xD), (' ', ' ')],
        ["upper"] = [('A', 'Z')],
        ["word"] = Word,
        ["xdigit"] = [('0', '9'), ('A', 'F'), ('a', 'f')],
    };

    /// <summary>Looks up a Perl class escape's letter: <c>d</c>, <c>s</c>, <c>w</c>, or their upper case for the complement.</summary>
    /// <param name="letter">The letter after the backslash.</param>
    /// <param name="set">The class, before any negation.</param>
    /// <param name="negated">Whether the escape names the complement.</param>
    /// <returns><see langword="true"/> when the letter names a Perl class.</returns>
    public static bool TryPerl(char letter, out GoRegexRuneSet set, out bool negated)
    {
        negated = char.IsAsciiLetterUpper(letter);
        bool found = Perl.TryGetValue(char.ToLowerInvariant(letter), out (int Lo, int Hi)[]? ranges);
        set = GoRegexRuneSet.Of(ranges ?? []);
        return found;
    }

    /// <summary>Looks up a POSIX class written <c>[:name:]</c> or <c>[:^name:]</c>.</summary>
    /// <param name="bracketed">The whole <c>[:...:]</c> text.</param>
    /// <param name="set">The class, before any negation.</param>
    /// <param name="negated">Whether the name starts with <c>^</c>.</param>
    /// <returns><see langword="true"/> when the name is one Go knows.</returns>
    public static bool TryPosix(string bracketed, out GoRegexRuneSet set, out bool negated)
    {
        string name = bracketed[2..^2];
        negated = name.StartsWith('^');
        bool found = Posix.TryGetValue(negated ? name[1..] : name, out (int Lo, int Hi)[]? ranges);
        set = GoRegexRuneSet.Of(ranges ?? []);
        return found;
    }
}
