using System.Text.RegularExpressions;
using Snip.Globset;

namespace Snip.Fd.Filters;

/// <summary>
/// fd's search pattern, matched against an entry's file name. A regular expression or fixed string
/// matches anywhere in the name; a glob matches the whole name. Regular expressions run on .NET's
/// non-backtracking engine, which, like fd's Rust engine, has no look-around or backreferences and
/// runs in linear time.
/// </summary>
public sealed class NamePattern
{
    private readonly Func<string, bool> isMatch;

    private NamePattern(string pattern, Func<string, bool> isMatch)
    {
        Pattern = pattern;
        this.isMatch = isMatch;
    }

    /// <summary>The pattern as given.</summary>
    public string Pattern { get; }

    /// <summary>Compiles <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The pattern as given; an empty one matches every name.</param>
    /// <param name="syntax">How to read it.</param>
    /// <param name="caseMode">How to compare letter case.</param>
    /// <returns>The compiled pattern.</returns>
    /// <exception cref="FormatException">The pattern is not valid; a glob's is a <see cref="GlobSyntaxException"/>.</exception>
    public static NamePattern Create(string pattern, PatternSyntax syntax, CaseMode caseMode)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        bool ignoreCase = IgnoresCase(pattern, caseMode);
        return syntax switch
        {
            PatternSyntax.Glob => CreateGlob(pattern, ignoreCase),
            PatternSyntax.FixedString => CreateRegex(pattern, Regex.Escape(pattern), ignoreCase),
            _ => CreateRegex(pattern, pattern.Replace("(?P<", "(?<", StringComparison.Ordinal), ignoreCase),
        };
    }

    /// <summary>Whether the pattern matches <paramref name="name"/>.</summary>
    /// <param name="name">The entry's file name.</param>
    public bool IsMatch(string name) => isMatch(name);

    /// <summary>
    /// Whether <paramref name="pattern"/> holds an uppercase letter that it means literally: a letter
    /// after a backslash (<c>\D</c>), a Unicode class name (<c>\p{Lu}</c>) and a group name
    /// (<c>(?&lt;Name&gt;</c>) do not count.
    /// </summary>
    /// <param name="pattern">The pattern.</param>
    public static bool HasUppercaseLiteral(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        int index = 0;
        while (index < pattern.Length)
        {
            int skipped = SkipNonLiteral(pattern, index);
            if (skipped == index && char.IsUpper(pattern[index]))
            {
                return true;
            }

            index = Math.Max(skipped, index + 1);
        }

        return false;
    }

    private static int SkipNonLiteral(string pattern, int index)
    {
        if (pattern[index] == '\\')
        {
            return SkipEscape(pattern, index);
        }

        if (string.CompareOrdinal(pattern, index, "(?<", 0, 3) == 0 || string.CompareOrdinal(pattern, index, "(?P<", 0, 4) == 0)
        {
            return SkipPast(pattern, index, '>');
        }

        return index;
    }

    private static int SkipEscape(string pattern, int index)
    {
        bool isClassName = index + 2 < pattern.Length && (pattern[index + 1] is 'p' or 'P') && pattern[index + 2] == '{';
        return isClassName ? SkipPast(pattern, index, '}') : index + 2;
    }

    private static int SkipPast(string pattern, int index, char end)
    {
        int found = pattern.IndexOf(end, index);
        return found < 0 ? pattern.Length : found + 1;
    }

    private static bool IgnoresCase(string pattern, CaseMode caseMode) => caseMode switch
    {
        CaseMode.Sensitive => false,
        CaseMode.Insensitive => true,
        _ => !HasUppercaseLiteral(pattern),
    };

    private static NamePattern CreateGlob(string pattern, bool ignoreCase)
    {
        Glob glob = Glob.Parse(pattern, new GlobOptions { CaseInsensitive = ignoreCase });
        return new NamePattern(pattern, glob.IsMatch);
    }

    private static NamePattern CreateRegex(string pattern, string expression, bool ignoreCase)
    {
        RegexOptions options = RegexOptions.NonBacktracking | RegexOptions.CultureInvariant
            | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
        try
        {
            Regex regex = new(expression, options);
            return new NamePattern(pattern, regex.IsMatch);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            throw new FormatException(exception.Message, exception);
        }
    }
}
