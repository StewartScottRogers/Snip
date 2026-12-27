using Snip.RustRegex.Structure;

namespace Snip.Fd.Filters;

/// <summary>Tells, as fd does, whether a pattern matches only names that start with a dot.</summary>
public static class LeadingDotPattern
{
    /// <summary>
    /// Whether fd sees that the pattern matches only names that start with a dot. Of regular expressions it sees only those that begin with
    /// the start of the text and a literal dot, such as <c>^\.git</c>; text to find anywhere is never one.
    /// </summary>
    /// <param name="pattern">The pattern as given.</param>
    /// <param name="syntax">How to read it.</param>
    /// <returns><see langword="true"/> when it is one; an invalid regular expression is not.</returns>
    public static bool IsOne(string pattern, PatternSyntax syntax)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return syntax switch
        {
            PatternSyntax.Regex => IsValid(pattern) && StartsWithADot(RustPattern.Read(pattern, new RustSyntaxFlags { IsUnicode = true }).Root),
            PatternSyntax.FixedString => false,
            _ => pattern.StartsWith('.'),
        };
    }

    private static bool StartsWithADot(RustNode regex)
    {
        IReadOnlyList<RustNode> parts = regex is RustConcatenation several ? several.Parts : [];
        return parts.Count > 1 && IsStartOfText(parts[0]) && parts[1] is RustLiteral literal && literal.Text.StartsWith('.');
    }

    private static bool IsStartOfText(RustNode node) =>
        node is RustAssertion assertion && (assertion.Text == @"\A" || (assertion.Text == "^" && !assertion.IsMultiline));

    private static bool IsValid(string pattern)
    {
        try
        {
            _ = NamePattern.Create(pattern, PatternSyntax.Regex, CaseMode.Sensitive);
            return true;
        }
        catch (RegexSizeException)
        {
            // fd looks at the pattern's parts before it compiles them, so one that is too large is still looked at.
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
