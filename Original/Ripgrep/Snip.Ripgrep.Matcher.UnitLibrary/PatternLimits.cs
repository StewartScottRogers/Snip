using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// What ripgrep's default engine refuses in patterns whose syntax is valid: too many parts in one another, a character that no match can hold,
/// and a compiled size over the limit. All of it is found out before .NET compiles anything (ADR-0352).
/// </summary>
internal sealed class PatternLimits
{
    private const string MetaCharacters = "\\.+*?()|[]{}^$#&-~";

    private readonly MatcherOptions options;
    private readonly RustPattern pattern;
    private readonly bool isLiteral;

    /// <summary>Reads the patterns.</summary>
    /// <param name="join">Gives all of them as one pattern, whose syntax is valid. Plain texts are not joined.</param>
    /// <param name="options">The search options.</param>
    /// <param name="ignoresCase">Whether letters match in either case.</param>
    public PatternLimits(Func<string> join, MatcherOptions options, bool ignoresCase)
    {
        this.options = options;
        isLiteral = options.Case == CaseMode.Sensitive && options.Patterns.All(IsLiteral);
        pattern = isLiteral
            ? RustPattern.OfLiterals(options.Patterns)
            : RustPattern.Read(
                join(),
                new RustSyntaxFlags(ignoresCase, IsMultiline: true, options is { Multiline: true, MultilineDotAll: true }, IsExtended: false, !options.NoUnicode));

        // Measuring goes as deep as the pattern does.
        IsTooLarge = pattern.TooDeep is null && ExceedsLimit();
    }

    /// <summary>The part that lies in too many others; null when there is none.</summary>
    public Range? TooDeep => pattern.TooDeep;

    /// <summary>Whether ripgrep's engine would take more than <c>--regex-size-limit</c> for the patterns.</summary>
    public bool IsTooLarge { get; }

    /// <summary>Whether a pattern is a plain text also without <c>-F</c>.</summary>
    /// <param name="pattern">The pattern.</param>
    public static bool HasNoMetaCharacter(string pattern) => !pattern.AsSpan().ContainsAny(MetaCharacters);

    /// <summary>Refuses patterns that name a character no match can hold, and then those that are too large, as ripgrep does.</summary>
    /// <exception cref="RipgrepPatternException">The patterns are refused.</exception>
    public void Check()
    {
        string? refusal = RefuseNul() ?? RefuseTerminator() ?? (IsTooLarge ? $"rg: compiled regex exceeds size limit of {options.RegexSizeLimit}\n" : null);
        if (refusal is not null)
        {
            throw new RipgrepPatternException(refusal);
        }
    }

    // ripgrep makes no pattern of plain texts, and so does not look for a NUL in them.
    private string? RefuseNul() => options.RefusesNul && !isLiteral ? NamedTerminator.RefuseNul(pattern.Root) : null;

    private string? RefuseTerminator() => options.Multiline ? null : NamedTerminator.Refuse(pattern.Root, options.LineTerminator);

    private bool ExceedsLimit() =>
        pattern.HasTooManyRanges
        || RustCompiledSize.Exceeds(
            Surround(pattern.Root), options.RegexSizeLimit, options.Multiline ? string.Empty : NamedTerminator.CharactersOf(options.LineTerminator));

    private bool IsLiteral(string text) =>
        (options.FixedStrings || HasNoMetaCharacter(text))
        && (options.Multiline || !text.AsSpan().ContainsAny(NamedTerminator.CharactersOf(options.LineTerminator)));

    /// <summary>Adds the two boundaries of <c>-w</c> or <c>-x</c>.</summary>
    private RustNode Surround(RustNode root)
    {
        RustAssertion boundary = new("\\b", IsMultiline: false);
        return options.WordRegexp || options.LineRegexp ? RustNode.Concatenate([boundary, root, boundary]) : root;
    }
}
