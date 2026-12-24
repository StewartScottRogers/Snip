namespace Snip.RustRegex.Structure;

/// <summary>What a pattern is made of. It is read without a regular expression being built, in time and memory that grow with the pattern's length alone.</summary>
/// <param name="Root">The whole pattern, simplified.</param>
/// <param name="TooDeep">The part that the regex crate refuses because it lies in more than 250 others; null when there is none.</param>
/// <param name="HasTooManyRanges">Whether its classes hold so many ranges that reading stopped. The regex crate needs more than 100 MB for as many.</param>
public sealed record RustPattern(RustNode Root, Range? TooDeep, bool HasTooManyRanges)
{
    /// <summary>How many parts of a pattern may lie in one another.</summary>
    internal const int NestingLimit = 250;

    /// <summary>The regex crate's refusal of a pattern that goes deeper.</summary>
    /// <param name="span">The part refused.</param>
    public static RegexSyntaxException RefuseNesting(Range span) =>
        new("exceed the maximum number of nested parentheses/brackets (250)", [span]);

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
}
