using System.Text.RegularExpressions;
using Snip.Ripgrep.Matcher.Supplementary;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>The .NET expressions of patterns in the regex crate's syntax, one for each kind of text. All but the first are compiled when a text first needs them.</summary>
internal sealed class RustExpressions
{
    private readonly string expression;
    private readonly RegexOptions regexOptions;
    private readonly LineTerminatorRewriter lineEnds;
    private readonly MatcherOptions options;
    private readonly bool asksForWords;
    private readonly TextPattern plain;
    private readonly Lazy<TextPattern> forInvalid;
    private readonly Lazy<TextPattern> forSupplementary;
    private readonly Lazy<TextPattern> forBoth;
    private readonly Lazy<TextPattern> forOtherWords;
    private readonly Lazy<TextPattern> forOtherWordsAndInvalid;

    private RegexOptions OptionsOnceFolded => regexOptions & ~RegexOptions.IgnoreCase;

    /// <summary>Compiles the expression for most texts. One that matches bytes keeps .NET's own case folding.</summary>
    /// <param name="expression">The expression, translated and valid.</param>
    /// <param name="withWholeCharacters">Gives the same expression with each character past U+FFFF written whole, as <c>\U0001F600</c>.</param>
    /// <param name="regexOptions">Their options.</param>
    /// <param name="lineEnds">What makes them see line ends as ripgrep does.</param>
    /// <param name="matchesBytes">Whether a pattern turns Unicode off, so that one expression does for every text.</param>
    /// <param name="options">The search options.</param>
    public RustExpressions(
        string expression, Func<string> withWholeCharacters, RegexOptions regexOptions, LineTerminatorRewriter lineEnds, bool matchesBytes, MatcherOptions options)
    {
        this.expression = expression;
        this.regexOptions = regexOptions;
        this.lineEnds = lineEnds;
        this.options = options;
        asksForWords = !matchesBytes && WordRewriter.Concerns(expression);
        string ending = lineEnds.Rewrite(expression);
        plain = matchesBytes
            ? new TextPattern(new CompiledPattern(options.NoUnicode ? AsciiRewriter.Rewrite(ending) : ending, regexOptions, options))
            : Compile(null, isForInvalid: false);
        Lazy<SupplementaryStandIns?> standIns = new(() => SupplementaryStandIns.For(withWholeCharacters(), regexOptions));
        Lazy<SupplementaryStandIns?> standInsTellingWords = new(() =>
            WordRewriter.HasBoundary(expression, regexOptions) ? SupplementaryStandIns.For(withWholeCharacters(), regexOptions, tellsWords: true) : standIns.Value);
        forOtherWords = new(() => Compile(standInsTellingWords.Value, isForInvalid: false, hasOtherWords: true));
        forOtherWordsAndInvalid = new(() => Compile(standInsTellingWords.Value, isForInvalid: true, hasOtherWords: true));
        forInvalid = new(() => matchesBytes ? plain : Compile(null, isForInvalid: true));
        forSupplementary = new(() => matchesBytes || standIns.Value is null ? plain : Compile(standIns.Value, isForInvalid: false));
        forBoth = new(() => matchesBytes || standIns.Value is null ? forInvalid.Value : Compile(standIns.Value, isForInvalid: true));
    }

    /// <summary>What to search a text with.</summary>
    /// <param name="text">The text.</param>
    public TextPattern For(SearchedText text) =>
        asksForWords && text.HasOtherWordCharacters ? (text.HasInvalidBytes ? forOtherWordsAndInvalid : forOtherWords).Value : ForWordsOfDotNet(text);

    private TextPattern ForWordsOfDotNet(SearchedText text) => (text.HasInvalidBytes, text.HasSupplementary) switch
    {
        (false, false) => plain,
        (true, false) => forInvalid.Value,
        (false, true) => forSupplementary.Value,
        _ => forBoth.Value,
    };

    /// <summary>Compiles an expression into which all forms of each letter are written where case is ignored.</summary>
    private TextPattern Compile(SupplementaryStandIns? standIns, bool isForInvalid, bool hasOtherWords = false)
    {
        string folded = Fold(lineEnds.Rewrite(standIns?.Expression ?? expression), hasOtherWords);
        string written = isForInvalid ? InvalidTextRewriter.Rewrite(folded, regexOptions.HasFlag(RegexOptions.Singleline)) : folded;
        return new TextPattern(hasOtherWords ? CompileBoundaries(written, standIns?.Word) : new CompiledPattern(written, OptionsOnceFolded, options), standIns);
    }

    private string Fold(string ending, bool hasOtherWords) =>
        CaseFoldingRewriter.Rewrite(hasOtherWords ? WordRewriter.RewriteClasses(ending, regexOptions) : ending, regexOptions);

    private CompiledPattern CompileBoundaries(string written, string? word) =>
        new(WordRewriter.RewriteBoundaries(written, OptionsOnceFolded, word), OptionsOnceFolded, options, simulatesWhenSlow: true);
}
