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

    private readonly CompiledPattern? pattern;

    private RipgrepMatcher(CompiledPattern? pattern, bool invertsMatch, bool searchesAcrossLines, bool testsLinesOneByOne)
    {
        this.pattern = pattern;
        InvertsMatch = invertsMatch;
        SearchesAcrossLines = searchesAcrossLines;
        TestsLinesOneByOne = testsLinesOneByOne;
    }

    /// <summary>Whether the lines searched for are those without a match (<c>-v</c>).</summary>
    public bool InvertsMatch { get; }

    /// <summary>
    /// Whether a match may cross lines, so that a file is searched as one text: under <c>-U</c>, unless no part of the patterns can
    /// match what ends a line. With <c>-P</c> ripgrep cannot tell, and always does.
    /// </summary>
    public bool SearchesAcrossLines { get; }

    /// <summary>
    /// Whether ripgrep, searching line by line, tests one line at a time rather than look for a match through many lines at once: with
    /// <c>-P</c>, and when the patterns name the start or end of the text. The same lines match, but its position when it stops differs.
    /// </summary>
    public bool TestsLinesOneByOne { get; }

    /// <summary>Builds the matcher for <paramref name="options"/>.</summary>
    /// <exception cref="RipgrepPatternException">ripgrep refuses the patterns; its error text is on the exception.</exception>
    /// <exception cref="NotSupportedException">A pattern uses a character class construct not yet translated.</exception>
    public static RipgrepMatcher Build(MatcherOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Patterns.Count == 0)
        {
            return new RipgrepMatcher(null, options.InvertMatch, searchesAcrossLines: false, testsLinesOneByOne: false);
        }

        string joined = Join(options);
        string expression = options.Pcre2 ? CheckPcre2(joined) : TranslateRust(joined);
        bool dotAll = options.Multiline && options.MultilineDotAll;
        string numbered = CaptureGroups.NumberInOpeningOrder(expression);
        string wrapped = Wrap(numbered, options);
        // Null with -P, whose patterns ripgrep does not look into.
        IReadOnlyCollection<PatternAtom>? atoms = options.Pcre2 ? null : PatternAtomReader.Read(wrapped, dotAll);
        bool searchesAcrossLines = MayCrossLines(atoms, options);
        LineTerminator anchored = AnchoredTerminator(options);
        string rewritten = new ExpressionRewriter(anchored, dotAll, options.NoUnicode).Rewrite(wrapped);
        CompiledPattern compiled = new(rewritten, RegexOptionsFor(options, anchored, dotAll), options);
        return new RipgrepMatcher(compiled, options.InvertMatch, searchesAcrossLines, TestsOneByOne(atoms));
    }

    /// <summary>Every match in <paramref name="text"/>, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<MatchSpan> FindMatches(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return [.. FindCapturesFrom(text, 0).Select(match => match.Span)];
    }

    /// <summary>Every match in <paramref name="text"/> with its capture groups, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<CapturedMatch> FindCaptures(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return [.. FindCapturesFrom(text, 0)];
    }

    /// <summary>
    /// Every match that starts at or after <paramref name="start"/>, leftmost first, found as it is asked for. An empty match straight
    /// after another match is left out, as ripgrep does.
    /// </summary>
    /// <param name="text">The text; the patterns see what is before <paramref name="start"/>.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternTimeoutException">A search took too long.</exception>
    public IEnumerable<CapturedMatch> FindCapturesFrom(string text, int start)
    {
        ArgumentNullException.ThrowIfNull(text);
        return pattern is null ? [] : FindEach(pattern, text, start);
    }

    /// <summary>The leftmost match at or after <paramref name="start"/>, found as if the text began there; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternTimeoutException">The search took too long.</exception>
    public MatchSpan? FindFirstInRest(string text, int start)
    {
        ArgumentNullException.ThrowIfNull(text);
        return pattern?.FindInRest(text, start) is { Success: true } match ? new MatchSpan(match.Index, match.Length) : null;
    }

    /// <summary>Whether ripgrep prints <paramref name="line"/>: it matches, or under <c>-v</c> it does not.</summary>
    /// <param name="line">A line without its terminator.</param>
    public bool SelectsLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return (pattern?.IsMatch(line) ?? false) != InvertsMatch;
    }

    private static IEnumerable<CapturedMatch> FindEach(CompiledPattern pattern, string text, int start)
    {
        Match match = pattern.FindInContext(text, start);
        while (match.Success)
        {
            yield return new CapturedMatch(match);
            match = FindAfter(pattern, text, match.Index + match.Length);
        }
    }

    /// <summary>The next match after one that ended at <paramref name="end"/>, which is never an empty one there, so that every search moves on.</summary>
    private static Match FindAfter(CompiledPattern pattern, string text, int end)
    {
        Match match = pattern.FindInContext(text, end);
        if (!match.Success || match.Index + match.Length > end)
        {
            return match;
        }

        return end < text.Length ? pattern.FindInContext(text, end + 1) : Match.Empty;
    }

    private static bool TestsOneByOne(IReadOnlyCollection<PatternAtom>? atoms) => atoms is null || atoms.Any(atom => atom.IsWholeTextAnchor);

    /// <summary>Whether a match may hold a line terminator. Searching line by line none may, and a pattern that names one is refused.</summary>
    private static bool MayCrossLines(IReadOnlyCollection<PatternAtom>? atoms, MatcherOptions options)
    {
        if (atoms is null)
        {
            return options.Multiline;
        }

        if (options.Multiline)
        {
            return NamedTerminator.MayMatch(atoms, options.LineTerminator);
        }

        return NamedTerminator.Refusal(atoms, options.LineTerminator) is string refusal ? throw new RipgrepPatternException(refusal) : false;
    }

    /// <summary>
    /// What <c>^</c> and <c>$</c> take for the end of a line. ripgrep tells only its default engine, and only line by line, that a
    /// NUL ends one.
    /// </summary>
    private static LineTerminator AnchoredTerminator(MatcherOptions options) =>
        options.LineTerminator == LineTerminator.Nul && (options.Multiline || options.Pcre2) ? LineTerminator.LineFeed : options.LineTerminator;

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

    private static RegexOptions RegexOptionsFor(MatcherOptions options, LineTerminator anchored, bool dotAll)
    {
        bool ignoreCase = options.Case switch
        {
            CaseMode.Insensitive => true,
            CaseMode.Smart => SmartCase.IgnoresCase(options.Patterns, options.FixedStrings),
            _ => false,
        };
        return RegexOptions.CultureInvariant
            | (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None)
            | (anchored == LineTerminator.LineFeed ? RegexOptions.Multiline : RegexOptions.None)
            | (dotAll ? RegexOptions.Singleline : RegexOptions.None);
    }
}
