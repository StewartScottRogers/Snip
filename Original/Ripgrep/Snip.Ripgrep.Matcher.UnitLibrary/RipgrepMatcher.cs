using System.Text;
using System.Text.RegularExpressions;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep's matcher, built from its patterns and search options: each pattern wrapped as <c>(?:...)</c>
/// and joined with <c>|</c>, read in the regex crate's syntax through <see cref="RustRegexTranslator"/>
/// (or as PCRE2 syntax under <c>-P</c>, ADR-0034), then compiled as one .NET regular expression.
/// Line by line, the caller passes each line without its terminator; under <c>-U</c> it passes the whole text.
/// </summary>
public sealed class RipgrepMatcher
{
    private const string RustMetaCharacters = "\\.+*?()|[]{}^$#&-~";

    private readonly Regex? regex;
    private readonly bool invertMatch;

    private RipgrepMatcher(Regex? regex, bool invertMatch)
    {
        this.regex = regex;
        this.invertMatch = invertMatch;
    }

    /// <summary>Builds the matcher for <paramref name="options"/>.</summary>
    /// <exception cref="RipgrepPatternException">ripgrep refuses the patterns; its error text is on the exception.</exception>
    /// <exception cref="NotSupportedException">A pattern uses a character class construct not yet translated.</exception>
    public static RipgrepMatcher Build(MatcherOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Patterns.Count == 0)
        {
            return new RipgrepMatcher(null, options.InvertMatch);
        }

        string joined = Join(options);
        RefuseLiteralNewline(joined, options);
        string expression = options.Pcre2 ? CheckPcre2(joined) : TranslateRust(joined);
        bool dotAll = options.Multiline && options.MultilineDotAll;
        string numbered = CaptureGroups.NumberInOpeningOrder(expression);
        string rewritten = new ExpressionRewriter(options.LineTerminator, dotAll, options.NoUnicode).Rewrite(Wrap(numbered, options));
        return new RipgrepMatcher(new Regex(rewritten, RegexOptionsFor(options, dotAll)), options.InvertMatch);
    }

    /// <summary>Every match in <paramref name="text"/>, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<MatchSpan> FindMatches(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return regex is null ? [] : regex.Matches(text).Select(match => new MatchSpan(match.Index, match.Length)).ToList();
    }

    /// <summary>Every match in <paramref name="text"/> with its capture groups, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<CapturedMatch> FindCaptures(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return regex is null ? [] : regex.Matches(text).Select(match => new CapturedMatch(match)).ToList();
    }

    /// <summary>Whether ripgrep prints <paramref name="line"/>: it matches, or under <c>-v</c> it does not.</summary>
    /// <param name="line">A line without its terminator.</param>
    public bool SelectsLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return (regex?.IsMatch(line) ?? false) != invertMatch;
    }

    /// <summary>Line by line, a line feed cannot match: ripgrep refuses a pattern that names one, unless <c>--null-data</c> makes NUL the terminator.</summary>
    private static void RefuseLiteralNewline(string joined, MatcherOptions options)
    {
        if (!options.Multiline && options.LineTerminator != LineTerminator.Nul && LiteralNewline.Appears(joined))
        {
            throw new RipgrepPatternException(LiteralNewline.ErrorText);
        }
    }

    private static string Join(MatcherOptions options) =>
        string.Join('|', options.Patterns.Select(pattern => "(?:" + (options.FixedStrings ? EscapeRust(pattern) : pattern) + ")"));

    /// <summary>The regex crate's <c>escape</c>: a backslash before every meta character.</summary>
    private static string EscapeRust(string literal)
    {
        StringBuilder escaped = new();
        foreach (char character in literal)
        {
            escaped.Append(RustMetaCharacters.Contains(character) ? "\\" : string.Empty).Append(character);
        }

        return escaped.ToString();
    }

    private static string CheckPcre2(string joined)
    {
        string translated = CaptureGroups.TranslatePythonNames(joined);
        try
        {
            _ = new Regex(translated);
        }
        catch (RegexParseException exception)
        {
            throw new RipgrepPatternException(Pcre2ErrorText.Describe(joined, exception));
        }

        return translated;
    }

    private static string TranslateRust(string joined)
    {
        TranslationBuffer translated;
        try
        {
            translated = RustRegexTranslator.Translate(joined);
        }
        catch (RegexSyntaxException exception)
        {
            throw new RipgrepPatternException(RegexErrorText.Describe(joined, exception));
        }

        string expression = translated.ToString();
        try
        {
            _ = new Regex(expression);
        }
        catch (RegexParseException exception)
        {
            int offset = translated.PatternOffset(exception.Offset, joined.Length);
            throw new RipgrepPatternException(RegexErrorText.Describe(joined, exception.Error, offset, exception.Message));
        }

        return expression;
    }

    /// <summary>Wraps the expression for <c>-x</c>, which wins over <c>-w</c>, or for <c>-w</c>'s half word boundaries.</summary>
    private static string Wrap(string expression, MatcherOptions options) => options switch
    {
        { LineRegexp: true } => "^(?:" + expression + ")$",
        { WordRegexp: true } => "(?<!\\w)(?:" + expression + ")(?!\\w)",
        _ => expression,
    };

    private static RegexOptions RegexOptionsFor(MatcherOptions options, bool dotAll)
    {
        bool ignoreCase = options.Case switch
        {
            CaseMode.Insensitive => true,
            CaseMode.Smart => SmartCase.IgnoresCase(options.Patterns, options.FixedStrings),
            _ => false,
        };
        return RegexOptions.CultureInvariant
            | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None)
            | (options.LineTerminator == LineTerminator.LineFeed ? RegexOptions.Multiline : RegexOptions.None)
            | (dotAll ? RegexOptions.Singleline : RegexOptions.None);
    }
}
