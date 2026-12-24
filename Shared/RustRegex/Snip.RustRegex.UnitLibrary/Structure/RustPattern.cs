namespace Snip.RustRegex.Structure;

/// <summary>What a pattern is made of. It is read without a regular expression being built, in time and memory that grow with the pattern's length alone.</summary>
/// <param name="Root">The whole pattern, simplified.</param>
/// <param name="TooDeep">The part that the regex crate refuses because it lies in more than 250 others; null when there is none.</param>
/// <param name="HasTooManyRanges">Whether its classes hold so many ranges that reading stopped. The regex crate needs more than 100 MB for as many.</param>
public sealed record RustPattern(RustNode Root, Range? TooDeep, bool HasTooManyRanges)
{
    /// <summary>How many parts of a pattern may lie in one another.</summary>
    internal const int NestingLimit = 250;

    /// <summary>The characters that can begin a part others lie in, or put one around what is before them.</summary>
    private const string NestingCharacters = "([*+?{";

    /// <summary>The most levels one of <see cref="NestingCharacters"/> can add: a group, the choice in it, and what stands in a row in that.</summary>
    private const int MostLevelsPerCharacter = 3;

    /// <summary>The levels a pattern can have without any of <see cref="NestingCharacters"/>: a choice, and what stands in a row in it.</summary>
    private const int MostLevelsWithout = 2;

    /// <summary>The first group that is closed but not opened or, without one, the innermost that is not closed; null when all are both.</summary>
    internal RegexFault? UnbalancedGroup { get; init; }

    /// <summary>The regex crate's refusal of a pattern that goes deeper.</summary>
    /// <param name="span">The part refused.</param>
    public static RegexSyntaxException RefuseNesting(Range span) =>
        new("exceed the maximum number of nested parentheses/brackets (250)", [span]);

    /// <summary>
    /// The regex crate's refusal of a pattern that goes too deep; null when it does not. Ask only after <see cref="RustRegexTranslator"/> took
    /// the pattern, since the crate names an error of syntax first, and before anything goes as deep as the pattern does.
    /// </summary>
    /// <param name="pattern">The pattern in the regex crate's syntax.</param>
    public static RegexSyntaxException? FindNestingRefusal(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        int nesting = pattern.Count(character => NestingCharacters.Contains(character, StringComparison.Ordinal));
        if (nesting <= (NestingLimit - MostLevelsWithout) / MostLevelsPerCharacter)
        {
            return null;
        }

        RustPattern read = Read(pattern, default);
        return read.TooDeep is Range span ? read.RefuseTooDeep(span) : null;
    }

    /// <summary>Reads a pattern. One that is not valid is read too, in some way: <see cref="RustRegexTranslator"/> is what refuses it.</summary>
    /// <param name="pattern">The pattern in the regex crate's syntax.</param>
    /// <param name="flags">The flags it starts with.</param>
    public static RustPattern Read(string pattern, RustSyntaxFlags flags)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new RustPatternReader(pattern, flags).Read();
    }

    /// <summary>The pattern that matches one of some texts as they are.</summary>
    /// <param name="texts">The texts; one at least.</param>
    public static RustPattern OfLiterals(IEnumerable<string> texts) =>
        new(RustNode.Alternate(texts.Select(text => text.Length == 0 ? (RustNode)new RustNothing() : new RustLiteral(text))), TooDeep: null, HasTooManyRanges: false);

    /// <summary>The refusal of this pattern, which goes too deep: that of an unbalanced group, which the regex crate finds first, or that of its depth.</summary>
    /// <param name="span">The part that lies too deep.</param>
    internal RegexSyntaxException RefuseTooDeep(Range span) =>
        UnbalancedGroup is RegexFault fault ? RegexSyntaxException.At(fault.Reason, fault.Start, fault.Length) : RefuseNesting(span);
}
