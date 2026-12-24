using System.Text;
using System.Text.RegularExpressions;
using Snip.Globset;
using Snip.RustRegex;
using Snip.RustRegex.Structure;

namespace Snip.Fd.Filters;

/// <summary>
/// fd's search pattern, matched against an entry's file name. A regular expression or fixed string
/// matches anywhere in the name; a glob matches the whole name. A regular expression is written in fd's regex crate syntax and translated to .NET's (ADR-0031); it runs on .NET's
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
    /// <exception cref="FormatException">The pattern is not valid: a <see cref="RegexSyntaxException"/> when the regex crate refuses it, a <see cref="RegexEngineException"/> when .NET refuses its translation, a <see cref="GlobSyntaxException"/> for a glob.</exception>
    public static NamePattern Create(string pattern, PatternSyntax syntax, CaseMode caseMode)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        bool ignoreCase = IgnoresCase(pattern, caseMode);
        return syntax switch
        {
            PatternSyntax.Glob => CreateGlob(pattern, ignoreCase),
            PatternSyntax.FixedString => CreateRegex(pattern, Regex.Escape(pattern), ignoreCase),
            _ => CreateRegex(pattern, pattern, ignoreCase),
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
            if (skipped == index ? char.IsUpper(pattern[index]) : IsUppercaseCodePoint(pattern, index))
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

        return string.CompareOrdinal(pattern, index, "(?", 0, 2) == 0 ? SkipFlags(pattern, index + 2) : index;
    }

    /// <summary>The index just past the flag letters from <paramref name="start"/>, such as the <c>U</c> of <c>(?U)</c>: a flag is no literal.</summary>
    private static int SkipFlags(string pattern, int start)
    {
        int length = pattern.AsSpan(start).IndexOfAnyExcept("imsxuUR-");
        return length < 0 ? pattern.Length : start + length;
    }

    /// <summary>Whether a <c>\x</c>, <c>\u</c> or <c>\U</c> escape at <paramref name="index"/> names an uppercase letter, as <c>\x{41}</c> does.</summary>
    private static bool IsUppercaseCodePoint(string pattern, int index) =>
        TryReadCodePoint(pattern, index, out int codePoint, out _) && Rune.IsUpper(new Rune(codePoint));

    /// <summary>Reads a well-formed <c>\x</c>, <c>\u</c> or <c>\U</c> escape at <paramref name="index"/>, and where it ends.</summary>
    private static bool TryReadCodePoint(string pattern, int index, out int codePoint, out int end)
    {
        codePoint = 0;
        end = index;
        if (pattern[index] != '\\' || index + 1 == pattern.Length || !RustEscapes.CodePointLetters.Contains(pattern[index + 1], StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            codePoint = RustEscapes.ReadCodePoint(pattern, ref end);
            return true;
        }
        catch (RegexSyntaxException)
        {
            return false;
        }
    }

    private static int SkipEscape(string pattern, int index)
    {
        return TryReadCodePoint(pattern, index, out _, out int end) ? end : SkipPropertyOrEscape(pattern, index);
    }

    /// <summary>The index just past a braced <c>\p{...}</c> at <paramref name="index"/>, or past any other two-character escape.</summary>
    private static int SkipPropertyOrEscape(string pattern, int index)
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

    private static NamePattern CreateRegex(string pattern, string rustExpression, bool ignoreCase)
    {
        TranslationBuffer translated;
        try
        {
            translated = RustRegexTranslator.Translate(rustExpression);
        }
        catch (NotSupportedException exception)
        {
            throw new FormatException(exception.Message, exception);
        }

        if (RustPattern.FindNestingRefusal(rustExpression) is RegexSyntaxException tooDeep)
        {
            throw tooDeep;
        }

        RegexOptions options = RegexOptions.CultureInvariant | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
        try
        {
            return new NamePattern(pattern, Compile(translated.ToString(), options).IsMatch);
        }
        catch (RegexParseException exception)
        {
            throw new RegexEngineException(exception.Error, translated.PatternOffset(exception.Offset, pattern.Length), exception);
        }
    }

    /// <summary>
    /// Compiles on the non-backtracking engine, which like the regex crate runs in linear time; a count
    /// too large for its automaton, such as <c>a{99999}</c>, which the regex crate accepts, falls back to the
    /// backtracking engine (ADR-0031).
    /// </summary>
    private static Regex Compile(string expression, RegexOptions options)
    {
        try
        {
            return new Regex(expression, options | RegexOptions.NonBacktracking);
        }
        catch (NotSupportedException)
        {
            return new Regex(expression, options);
        }
    }
}
