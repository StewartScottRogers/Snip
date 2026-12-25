using System.Text;
using System.Text.RegularExpressions;
using Snip.Ripgrep.Matcher.Pcre2;
using Snip.RustRegex;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep's matcher, built from its patterns and search options: each pattern wrapped as <c>(?:...)</c>
/// and joined with <c>|</c>, read in the regex crate's syntax through <see cref="RustRegexTranslator"/>
/// (or in PCRE2's under <c>-P</c>, through <see cref="Pcre2Pattern"/>), then compiled as one .NET regular expression.
/// Line by line, the caller passes each line without its terminator; under <c>-U</c> it passes the whole text.
/// </summary>
public sealed class RipgrepMatcher
{
    private const string RustMetaCharacters = "\\.+*?()|[]{}^$#&-~";

    /// <summary>A flag group that turns Unicode off, after which a pattern matches bytes.</summary>
    private static readonly Regex ByteFlag = new(@"\(\?[a-zA-Z]*-[a-zA-Z]*u", RegexOptions.CultureInvariant);

    // Null when there are no patterns.
    private readonly Func<SearchedText, CompiledPattern>? patternFor;

    private RipgrepMatcher(Func<SearchedText, CompiledPattern>? patternFor, bool invertsMatch, bool searchesAcrossLines, bool testsLinesOneByOne)
    {
        this.patternFor = patternFor;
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

    /// <summary>
    /// Whether a match may hold the carriage return before a line feed although <c>--crlf</c> makes it a part of what ends a line: under <c>-U</c>, as in <c>[\r]</c>.
    /// </summary>
    public bool MayMatchCarriageReturn { get; private init; }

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

        // ripgrep does not look into PCRE2's patterns, and so cannot tell whether a match may cross lines.
        return options.Pcre2
            ? new RipgrepMatcher(new Pcre2Expressions(joined, options).For, options.InvertMatch, options.Multiline, testsLinesOneByOne: true)
            : BuildForRust(joined, options);
    }

    /// <summary>Every match in <paramref name="text"/>, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<MatchSpan> FindMatches(SearchedText text) => [.. FindCapturesFrom(text, 0).Select(match => match.Span)];

    /// <summary>Every match in <paramref name="text"/> with its capture groups, leftmost first; none when there are no patterns.</summary>
    /// <param name="text">A line without its terminator, or under <c>-U</c> the whole text.</param>
    public IReadOnlyList<CapturedMatch> FindCaptures(SearchedText text) => [.. FindCapturesFrom(text, 0)];

    /// <summary>
    /// Every match that starts at or after <paramref name="start"/>, leftmost first, found as it is asked for. An empty match straight
    /// after another match is left out, as ripgrep does.
    /// </summary>
    /// <param name="text">The text; the patterns see what is before <paramref name="start"/>.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">A search took too long, or .NET failed.</exception>
    public IEnumerable<CapturedMatch> FindCapturesFrom(SearchedText text, int start) =>
        patternFor?.Invoke(text) is CompiledPattern used ? FindEach(used, text.Characters, start) : [];

    /// <summary>The leftmost match at or after <paramref name="start"/>, found as if the text began there; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public MatchSpan? FindFirstInRest(SearchedText text, int start) =>
        patternFor?.Invoke(text).FindInRest(text.Characters, start)?.Span;

    /// <summary>Whether ripgrep prints <paramref name="line"/>: it matches, or under <c>-v</c> it does not.</summary>
    /// <param name="line">A line without its terminator.</param>
    public bool SelectsLine(SearchedText line) => (patternFor?.Invoke(line).IsMatch(line.Characters) ?? false) != InvertsMatch;

    /// <summary>Builds the matcher for patterns in the regex crate's syntax.</summary>
    /// <param name="joined">The patterns joined as one.</param>
    /// <param name="options">The search options.</param>
    private static RipgrepMatcher BuildForRust(string joined, MatcherOptions options)
    {
        bool dotAll = options.Multiline && options.MultilineDotAll;
        string wrapped = Wrap(CaptureGroups.NumberInOpeningOrder(TranslateRust(joined, options)), options);
        IReadOnlyCollection<PatternAtom> atoms = PatternAtomReader.Read(wrapped, dotAll);
        LineTerminator anchored = AnchoredTerminator(options);
        string ending = new LineTerminatorRewriter(anchored, dotAll, options.Multiline).Rewrite(wrapped);
        (string rewritten, RegexOptions regexOptions) = FoldCase(
            options.NoUnicode ? AsciiRewriter.Rewrite(ending) : ending, RegexOptionsFor(options, anchored, dotAll), options);
        CompiledPattern compiled = new(rewritten, regexOptions, options);

        // For text with bytes that are not UTF-8, which few files hold.
        Lazy<CompiledPattern> compiledForInvalid = new(() =>
            MatchesBytes(options) ? compiled : new CompiledPattern(InvalidTextRewriter.Rewrite(rewritten, dotAll), regexOptions, options));
        return new RipgrepMatcher(
            text => text.HasInvalidBytes ? compiledForInvalid.Value : compiled,
            options.InvertMatch,
            options.Multiline && NamedTerminator.MayMatch(atoms, options.LineTerminator),
            atoms.Any(atom => atom.IsWholeTextAnchor))
        {
            MayMatchCarriageReturn = SeesCarriageReturns(options),
        };
    }

    private static bool SeesCarriageReturns(MatcherOptions options) => options.Multiline && options.LineTerminator == LineTerminator.CarriageReturnLineFeed;

    private static bool MatchesBytes(MatcherOptions options) =>
        options.NoUnicode || (!options.FixedStrings && options.Patterns.Any(ByteFlag.IsMatch));

    /// <summary>Writes all forms of each letter into an expression that ignores case. One that matches bytes keeps .NET's own folding.</summary>
    private static (string Expression, RegexOptions Options) FoldCase(string expression, RegexOptions regexOptions, MatcherOptions options) => MatchesBytes(options)
        ? (expression, regexOptions)
        : (CaseFoldingRewriter.Rewrite(expression, regexOptions), regexOptions & ~RegexOptions.IgnoreCase);

    private static IEnumerable<CapturedMatch> FindEach(CompiledPattern pattern, string text, int start)
    {
        for (CapturedMatch? match = pattern.FindInContext(text, start); match is not null; match = FindAfter(pattern, text, match.Span))
        {
            yield return match;
        }
    }

    /// <summary>
    /// The next match, which is never an empty one where <paramref name="previous"/> ended, so that every search moves on. After an empty match
    /// ripgrep searches from the next character on, which <c>\G</c> shows.
    /// </summary>
    private static CapturedMatch? FindAfter(CompiledPattern pattern, string text, MatchSpan previous)
    {
        int end = previous.Index + previous.Length;
        if (previous.Length > 0)
        {
            CapturedMatch? match = pattern.FindInContext(text, end);
            if (match is null || match.Span.Index + match.Span.Length > end)
            {
                return match;
            }
        }

        return end < text.Length ? pattern.FindInContext(text, end + LengthOfCharacter(text, end)) : null;
    }

    private static int LengthOfCharacter(string text, int index) => char.IsSurrogatePair(text, index) ? 2 : 1;

    /// <summary>
    /// What <c>^</c> and <c>$</c> take for the end of a line. ripgrep tells its engine only line by line that a NUL ends one.
    /// </summary>
    private static LineTerminator AnchoredTerminator(MatcherOptions options) =>
        options.LineTerminator == LineTerminator.Nul && options.Multiline ? LineTerminator.LineFeed : options.LineTerminator;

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

    private static string TranslateRust(string joined, MatcherOptions options)
    {
        TranslationBuffer translated;
        PatternLimits limits;
        try
        {
            translated = RustRegexTranslator.Translate(joined);
            limits = new PatternLimits(joined, options, IgnoresCase(options));
            if (limits.TooDeep is Range span)
            {
                throw RustPattern.RefuseNesting(span);
            }
        }
        catch (RegexSyntaxException exception)
        {
            throw new RipgrepPatternException(RegexErrorText.Describe(joined, exception));
        }

        string expression = translated.ToString();
        if (!limits.IsTooLarge)
        {
            RefuseInvalid(joined, translated, expression);
        }

        limits.Check();
        return expression;
    }

    /// <summary>Refuses what .NET finds to be no valid expression. This compiles it, so it must not be too large.</summary>
    private static void RefuseInvalid(string joined, TranslationBuffer translated, string expression)
    {
        try
        {
            _ = new Regex(expression);
        }
        catch (RegexParseException exception)
        {
            int offset = translated.PatternOffset(exception.Offset, joined.Length);
            throw new RipgrepPatternException(RegexErrorText.Describe(joined, exception.Error, offset, exception.Message));
        }
    }

    /// <summary>Wraps the expression for <c>-x</c>, which wins over <c>-w</c>, or for <c>-w</c>'s half word boundaries.</summary>
    private static string Wrap(string expression, MatcherOptions options) => options switch
    {
        { LineRegexp: true } => "^(?:" + expression + ")$",
        { WordRegexp: true } => "(?<!\\w)(?:" + expression + ")(?!\\w)",
        _ => expression,
    };

    private static bool IgnoresCase(MatcherOptions options) => options.Case switch
    {
        CaseMode.Insensitive => true,
        CaseMode.Smart => SmartCase.IgnoresCase(options.Patterns, options.FixedStrings),
        _ => false,
    };

    private static RegexOptions RegexOptionsFor(MatcherOptions options, LineTerminator anchored, bool dotAll) =>
        RegexOptions.CultureInvariant
        | (IgnoresCase(options) ? RegexOptions.IgnoreCase : RegexOptions.None)
        | (anchored == LineTerminator.LineFeed ? RegexOptions.Multiline : RegexOptions.None)
        | (dotAll ? RegexOptions.Singleline : RegexOptions.None);
}
