using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Describes a pattern that uses .NET syntax Go's linear-time regular expressions do not have (lookaround, atomic and
/// conditional groups, backreferences, <c>\G</c>), in the words of Go's <c>regexp/syntax</c>, measured on mlr 6.24.0.
/// </summary>
internal static class GoRefusedRegexSyntax
{
    // Other escapes and bracket expressions are matched first, so that nothing inside them is taken for a construct.
    private static readonly Regex Constructs = new(
        @"(?<escape>\\[1-9kG])|(?<perl>\(\?[=!>(])|(?<name>\(\?<[=!])|\\.|\[\^?\]?(?:\\.|[^\]\\])*\]",
        RegexOptions.CultureInvariant | RegexOptions.Singleline | RegexOptions.NonBacktracking);

    /// <summary>Describes the first construct Go refuses.</summary>
    /// <param name="pattern">The pattern, without its delimiters.</param>
    /// <returns>Go's description, or <see langword="null"/> when the pattern holds none of the constructs.</returns>
    public static string? Describe(string pattern)
    {
        foreach (Match match in Constructs.Matches(pattern))
        {
            if (match.Groups["escape"].Success)
            {
                return $"invalid escape sequence: `{match.Value}`";
            }

            if (match.Groups["perl"].Success)
            {
                return $"invalid or unsupported Perl syntax: `{match.Value}`";
            }

            if (match.Groups["name"].Success)
            {
                return $"invalid named capture: `{pattern[match.Index..]}`";
            }
        }

        return null;
    }
}
