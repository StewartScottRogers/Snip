using System.Text;
using System.Text.RegularExpressions;
using Snip.Globset;
using Snip.RustRegex;
using Snip.RustRegex.Simulation;
using Snip.RustRegex.Structure;

namespace Snip.Fd.Filters;

/// <summary>
/// One of fd's search patterns, matched against an entry's file name, or its whole path with <c>-p</c>. A regular expression or fixed string
/// matches anywhere in the name; a glob and an exact string match the whole name. A regular expression
/// is written in fd's regex crate syntax and translated to .NET's (ADR-0031); it runs on .NET's non-backtracking engine, which, like fd's Rust engine, has no look-around or backreferences and
/// runs in linear time.
/// </summary>
public sealed class NamePattern
{
    private const string RustSyntaxCharacters = @"\.+*?()|[]{}^$#&-~";

    /// <summary>What Rust counts as uppercase beside capital letters: Roman numerals and letters in a circle, square or box.</summary>
    private static readonly (int First, int Last)[] OtherUppercase = [(0x2160, 0x216F), (0x24B6, 0x24CF), (0x1F130, 0x1F149), (0x1F150, 0x1F169), (0x1F170, 0x1F189)];

    private readonly Func<string, bool> isMatch;

    private NamePattern(string pattern, Func<string, bool> isMatch)
    {
        Pattern = pattern;
        this.isMatch = isMatch;
    }

    /// <summary>The pattern as given.</summary>
    public string Pattern { get; }

    /// <summary>Compiles patterns that a name must all match, as fd does: with smart case, a capital letter in one makes them all case-sensitive.</summary>
    /// <param name="patterns">The patterns as given, in fd's order. One that is empty, alone and not exact, is left out, for it matches every name.</param>
    /// <param name="syntax">How to read them.</param>
    /// <param name="caseMode">How to compare letter case.</param>
    /// <returns>The compiled patterns.</returns>
    /// <exception cref="NamePatternException">A pattern is not valid; the first that is not is named, and its inner exception is that of <see cref="Create"/>.</exception>
    public static IReadOnlyList<NamePattern> CreateAll(IReadOnlyList<string> patterns, PatternSyntax syntax, CaseMode caseMode)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        if (patterns is [""] && syntax != PatternSyntax.Exact)
        {
            return [];
        }

        CaseMode shared = patterns.All(pattern => IgnoresCase(pattern, syntax, caseMode)) ? CaseMode.Insensitive : CaseMode.Sensitive;
        return [.. patterns.Select(pattern => CreateOneOfAll(pattern, syntax, shared))];
    }

    private static NamePattern CreateOneOfAll(string pattern, PatternSyntax syntax, CaseMode caseMode)
    {
        try
        {
            return Create(pattern, syntax, caseMode);
        }
        catch (FormatException exception)
        {
            throw new NamePatternException(pattern, exception);
        }
    }

    /// <summary>Compiles <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The pattern as given; an empty one matches every name.</param>
    /// <param name="syntax">How to read it.</param>
    /// <param name="caseMode">How to compare letter case.</param>
    /// <returns>The compiled pattern.</returns>
    /// <exception cref="FormatException">The pattern is not valid: a <see cref="RegexSyntaxException"/> when the regex crate refuses it, a <see cref="RegexSizeException"/> when it would be too large, a <see cref="RegexEngineException"/> when .NET refuses its translation, a <see cref="GlobSyntaxException"/> for a glob.</exception>
    public static NamePattern Create(string pattern, PatternSyntax syntax, CaseMode caseMode)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        bool ignoreCase = IgnoresCase(pattern, syntax, caseMode);
        return syntax switch
        {
            PatternSyntax.Glob => CreateGlob(pattern, ignoreCase, Path.DirectorySeparatorChar == '\\'),
            PatternSyntax.FixedString when ignoreCase => CreateRegex(pattern, EscapeForRust(pattern), ignoreCase),
            PatternSyntax.FixedString => new NamePattern(pattern, name => name.Contains(pattern, StringComparison.Ordinal)),
            PatternSyntax.Exact when ignoreCase => CreateRegex(pattern, $@"\A{EscapeForRust(pattern)}\z", ignoreCase),
            PatternSyntax.Exact => new NamePattern(pattern, name => string.Equals(name, pattern, StringComparison.Ordinal)),
            _ => CreateRegex(pattern, pattern, ignoreCase),
        };
    }

    /// <summary>Whether the pattern matches <paramref name="name"/>.</summary>
    /// <param name="name">The entry's file name, or its whole path.</param>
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
            if (skipped == index ? IsUppercaseAt(pattern, index) : IsUppercaseCodePoint(pattern, index))
            {
                return true;
            }

            index = Math.Max(skipped, index + 1);
        }

        return false;
    }

    /// <summary>The pattern with a backslash before each character that means something in the regex crate's syntax, as its <c>escape</c> writes it.</summary>
    private static string EscapeForRust(string text)
    {
        StringBuilder escaped = new(text.Length);
        foreach (char character in text)
        {
            escaped.Append(RustSyntaxCharacters.Contains(character, StringComparison.Ordinal) ? "\\" : string.Empty).Append(character);
        }

        return escaped.ToString();
    }

    private static bool IsUppercaseAt(string text, int index) => Rune.TryGetRuneAt(text, index, out Rune character) && IsUppercase(character);

    // None of the others comes before the first range, so most characters are told apart without a look through the ranges.
    private static bool IsUppercase(Rune character) =>
        Rune.IsUpper(character) || (character.Value >= OtherUppercase[0].First && OtherUppercase.Any(range => character.Value >= range.First && character.Value <= range.Last));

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
        TryReadCodePoint(pattern, index, out int codePoint, out _) && IsUppercase(new Rune(codePoint));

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

    private static bool IgnoresCase(string pattern, PatternSyntax syntax, CaseMode caseMode) => caseMode switch
    {
        CaseMode.Sensitive => false,
        CaseMode.Insensitive => true,
        _ when syntax == PatternSyntax.Regex => !HasUppercaseLiteral(pattern),
        _ => !Enumerable.Range(0, pattern.Length).Any(index => IsUppercaseAt(pattern, index)),
    };

    /// <summary>Compiles a glob as fd's globset does for one platform: on Windows a backslash is a separator and escapes nothing.</summary>
    internal static NamePattern CreateGlob(string pattern, bool ignoreCase, bool isWindows)
    {
        GlobOptions options = new() { CaseInsensitive = ignoreCase, LiteralSeparator = true, BackslashEscapes = !isWindows };
        Glob glob = Glob.Parse(isWindows ? WithSlashesOutsideClasses(pattern) : pattern, options);
        return new NamePattern(pattern, isWindows ? name => glob.IsMatch(name.Replace('\\', '/')) : glob.IsMatch);
    }

    /// <summary>The glob with '/' for each backslash, but not within <c>[...]</c>, where a backslash is a character that no path holds.</summary>
    private static string WithSlashesOutsideClasses(string glob)
    {
        char[] written = glob.ToCharArray();
        for (int index = 0; index < written.Length; index++)
        {
            if (written[index] == '[')
            {
                index = ClassEnd(glob, index);
            }
            else if (written[index] == '\\')
            {
                written[index] = '/';
            }
        }

        return new string(written);
    }

    /// <summary>Where the class that starts at <paramref name="start"/> ends; a <c>]</c> right at its start is one of its characters.</summary>
    private static int ClassEnd(string glob, int start)
    {
        bool isNegated = glob.AsSpan(start + 1, Math.Min(1, glob.Length - start - 1)).ContainsAny('!', '^');
        int firstMember = start + (isNegated ? 2 : 1);
        int end = glob.IndexOf(']', Math.Min(firstMember + 1, glob.Length));
        return end < 0 ? glob.Length : end;
    }

    /// <summary>
    /// Whether the regex crate would compile the pattern past its limit, worked out from its parts with the flags fd reads it with (ADR-0486).
    /// </summary>
    private static bool IsTooLarge(string rustExpression, bool ignoreCase)
    {
        RustSyntaxFlags flags = new(ignoreCase, IsMultiline: false, IsDotAll: true, IsExtended: false, IsUnicode: true);
        RustPattern read = RustPattern.Read(rustExpression, flags);
        return RustCompiledSize.Exceeds(read, RegexSizeException.SizeLimit, string.Empty, countsCaptures: false);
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

        // As fd does: the translator's errors of syntax first, then of depth, then of size, all before .NET is given anything.
        if (RustPattern.FindNestingRefusal(rustExpression) is RegexSyntaxException tooDeep)
        {
            throw tooDeep;
        }

        if (IsTooLarge(rustExpression, ignoreCase))
        {
            throw new RegexSizeException();
        }

        RegexOptions options = RegexOptions.CultureInvariant | RegexOptions.Singleline | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
        string expression = translated.ToString();
        try
        {
            // Parsed as translated first, so that an error's offset is one in the translation, and only a valid expression is rewritten.
            _ = new Regex(expression, options);

            // .NET's own case folding leaves 50 pairs of letters out, so all forms of each letter are written into the expression instead.
            string folded = CaseFoldingRewriter.Rewrite(expression, options, foldsPairs: true);
            return new NamePattern(pattern, Compile(folded, options & ~RegexOptions.IgnoreCase));
        }
        catch (RegexParseException exception)
        {
            throw new RegexEngineException(exception.Error, translated.PatternOffset(exception.Offset, pattern.Length), exception);
        }
    }

    /// <summary>
    /// Compiles on .NET's non-backtracking engine, which like the regex crate runs in linear time. It refuses an expression with a
    /// look-around, such as <c>\b{start}</c>, and a count too large for its automaton, such as <c>a{99999}</c>, and it is wrong about some
    /// expressions that repeat what can match no text. <see cref="SimulatedPattern"/> matches all of those, in linear time too (ADR-0495).
    /// .NET's backtracking engine is never used: it can run without end.
    /// </summary>
    private static Func<string, bool> Compile(string expression, RegexOptions options)
    {
        Regex linear;
        try
        {
            linear = new Regex(expression, options | RegexOptions.NonBacktracking);
        }
        catch (NotSupportedException)
        {
            return Simulate(SimulatedPattern.Read(expression, options, TimeSpan.MaxValue));
        }

        return SimulatedPattern.ReadIfNeeded(expression, options, TimeSpan.MaxValue) is SimulatedPattern simulated ? Simulate(simulated) : linear.IsMatch;
    }

    private static Func<string, bool> Simulate(SimulatedPattern pattern) => name => pattern.Find(name, textStart: 0, start: 0) is not null;
}
