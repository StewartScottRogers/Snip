using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;
using Snip.Ripgrep.Matcher.Pcre2;
using Snip.Ripgrep.Matcher.PlainTexts;
using Snip.RustRegex;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep's matcher, built from its patterns and search options: each pattern wrapped as <c>(?:...)</c>
/// and joined with <c>|</c>, read in the regex crate's syntax through <see cref="RustRegexTranslator"/>
/// (or in PCRE2's under <c>-P</c>, through <see cref="Pcre2Pattern"/>), then compiled as one .NET regular expression. A long list of
/// plain texts is searched for without one, by <see cref="PlainTextSearch"/>.
/// Line by line, the caller passes each line without its terminator; under <c>-U</c> it passes the whole text.
/// </summary>
public sealed class RipgrepMatcher
{
    private const string RustMetaCharacters = "\\.+*?()|[]{}^$#&-~";

    // Two texts of characters no pattern is likely to name: with no word boundary between them, and with one.
    private const string NotAWordThenNot = "\uE000\uE000";

    private const string WordThenNot = "\uA66E\uE000";

    // As the bytes of one character look from between them: beside none does a half boundary or \B hold.
    private static readonly SearchedText BrokenBytes = new("\uFFFF\uFFFF", HasInvalidBytes: true);

    /// <summary>A flag group that turns Unicode off, after which a pattern matches bytes.</summary>
    private static readonly Regex ByteFlag = new(@"\(\?[a-zA-Z]*-[a-zA-Z]*u", RegexOptions.CultureInvariant);

    // Null when there are no patterns.
    private readonly Func<SearchedText, ITextSearch>? patternFor;

    private RipgrepMatcher(Func<SearchedText, ITextSearch>? patternFor, bool invertsMatch, bool searchesAcrossLines, bool testsLinesOneByOne)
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

    /// <summary>
    /// Whether the text before a line can change what matches in it, when ripgrep's printer looks for matches with the buffer before the
    /// line in view: under <c>-P</c>, when the patterns name the start or end of the text, and as <see cref="SeesAroundRecords"/> says.
    /// </summary>
    public bool SeesPrecedingText { get; private init; }

    /// <summary>
    /// Whether, searching record by record, <c>^</c> or <c>$</c> can tell that a NUL stands beside a record: under <c>-U</c> with
    /// <c>--null-data</c>, where only a line feed ends a line for them.
    /// </summary>
    public bool SeesAroundRecords { get; private init; }

    /// <summary>
    /// Whether the patterns match no text wherever a search stands, as <c>x*</c> does and <c>\b</c> does not. ripgrep then finds an empty
    /// match between the bytes of one character too.
    /// </summary>
    public bool MatchesEmptyAnywhere =>
        MatchesEmptyInside(NotAWordThenNot) && MatchesEmptyInside(WordThenNot) && MatchesEmptyInside(BrokenBytes);

    /// <summary>Builds the matcher for <paramref name="options"/>.</summary>
    /// <exception cref="RipgrepPatternException">ripgrep refuses the patterns; its error text is on the exception.</exception>
    /// <exception cref="NotSupportedException">A pattern uses a character class construct not yet translated.</exception>
    /// <exception cref="OperationCanceledException"><see cref="MatcherOptions.Cancellation"/> was cancelled.</exception>
    public static RipgrepMatcher Build(MatcherOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Patterns.Count == 0)
        {
            return new RipgrepMatcher(null, options.InvertMatch, searchesAcrossLines: false, testsLinesOneByOne: false);
        }

        if (PlainTextSearch.CanSearchFor(options))
        {
            return BuildForPlainTexts(options);
        }

        string joined = Join(options);

        // ripgrep does not look into PCRE2's patterns, and so cannot tell whether a match may cross lines.
        return options.Pcre2
            ? new RipgrepMatcher(new Pcre2Expressions(joined, options).For, options.InvertMatch, options.Multiline, testsLinesOneByOne: true)
            {
                SeesPrecedingText = true,
            }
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
        patternFor?.Invoke(text).FindEach(text.Characters, start) ?? [];

    /// <summary>The leftmost match at or after <paramref name="start"/>, found as if the text began there; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public MatchSpan? FindFirstInRest(SearchedText text, int start) =>
        patternFor?.Invoke(text).FindInRest(text.Characters, start)?.Span;

    /// <summary>Whether ripgrep prints <paramref name="line"/>: it matches, or under <c>-v</c> it does not.</summary>
    /// <param name="line">A line without its terminator.</param>
    public bool SelectsLine(SearchedText line) => (patternFor?.Invoke(line).IsMatch(line.Characters) ?? false) != InvertsMatch;

    private bool MatchesEmptyInside(SearchedText text) => FindCapturesFrom(text, 1).Select(match => match.Span).Contains(new MatchSpan(1, 0));

    /// <summary>Builds the matcher for plain texts none of which holds a character that ends a line.</summary>
    /// <param name="options">The search options.</param>
    private static RipgrepMatcher BuildForPlainTexts(MatcherOptions options)
    {
        bool ignoresCase = IgnoresCase(options);
        new PatternLimits(() => Join(options), options, ignoresCase).Check();
        PlainTextSearch search = new(options.Patterns, ignoresCase, options.Cancellation);
        return new RipgrepMatcher(_ => search, options.InvertMatch, searchesAcrossLines: false, testsLinesOneByOne: false)
        {
            MayMatchCarriageReturn = SeesCarriageReturns(options),
        };
    }

    /// <summary>Builds the matcher for patterns in the regex crate's syntax.</summary>
    /// <param name="joined">The patterns joined as one.</param>
    /// <param name="options">The search options.</param>
    private static RipgrepMatcher BuildForRust(string joined, MatcherOptions options)
    {
        bool dotAll = options.Multiline && options.MultilineDotAll;
        string wrapped = Wrap(CaptureGroups.NumberInOpeningOrder(TranslateRust(joined, options)), options);
        IReadOnlyCollection<PatternAtom> atoms = PatternAtomReader.Read(wrapped, dotAll);
        LineTerminator anchored = AnchoredTerminator(options);
        bool searchesAcrossLines = options.Multiline && NamedTerminator.MayMatch(atoms, options.LineTerminator);
        bool namesTextEnds = atoms.Any(atom => atom.IsWholeTextAnchor);
        bool seesAroundRecords = !searchesAcrossLines && SeesAroundRecordsWith(atoms, options);
        RustExpressions expressions = new(
            wrapped,
            () => Wrap(CaptureGroups.NumberInOpeningOrder(RustRegexTranslator.TranslateKeepingCharactersWhole(joined).ToString()), options),
            RegexOptionsFor(options, anchored, dotAll),
            new LineTerminatorRewriter(anchored, dotAll, options.Multiline, looksBesideNuls: namesTextEnds),
            MatchesBytes(options),
            options);
        // With -U and --null-data ripgrep looks through whole buffers also for a pattern that names the start or end of the text.
        bool testsLinesOneByOne = namesTextEnds && !seesAroundRecords;
        return new RipgrepMatcher(expressions.For, options.InvertMatch, searchesAcrossLines, testsLinesOneByOne)
        {
            MayMatchCarriageReturn = SeesCarriageReturns(options),
            SeesPrecedingText = namesTextEnds || seesAroundRecords,
            SeesAroundRecords = seesAroundRecords,
        };
    }

    // Under -U only a line feed ends a line for ^ and $, so they, as \A and \z, can tell a NUL beside a record.
    private static bool SeesAroundRecordsWith(IReadOnlyCollection<PatternAtom> atoms, MatcherOptions options) =>
        options is { Multiline: true, LineTerminator: LineTerminator.Nul } && atoms.Any(atom => atom.IsWholeTextAnchor || atom.Text is "^" or "$");

    private static bool SeesCarriageReturns(MatcherOptions options) => options.Multiline && options.LineTerminator == LineTerminator.CarriageReturnLineFeed;

    private static bool MatchesBytes(MatcherOptions options) =>
        options.NoUnicode || (!options.FixedStrings && options.Patterns.Any(ByteFlag.IsMatch));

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
            translated = RustRegexTranslator.TranslateKeepingWordClasses(joined);
            limits = new PatternLimits(() => joined, options, IgnoresCase(options));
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
