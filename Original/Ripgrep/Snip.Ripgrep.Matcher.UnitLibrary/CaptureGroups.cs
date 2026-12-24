using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites how an expression opens its capture groups, where .NET reads them otherwise than the regex crate does.
/// </summary>
internal static class CaptureGroups
{
    // Escapes, character classes, comments and the start of a condition come first, so that no parenthesis in them counts.
    private static readonly Regex Tokens = new(
        @"\\.|\[\^?\]?(?:\\.|[^\]\\])*|\(\?\#[^)]*|\(\?\(|(?<named>\(\?(?:<(?![=!])|'))|(?<unnamed>\((?!\?))",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    /// <summary>
    /// Numbers the groups in the order they open. .NET numbers the unnamed ones first, but gives a named one the first
    /// number that no group carries explicitly, so writing the numbers of the unnamed ones is enough.
    /// </summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <returns>The expression; unchanged when it names no group.</returns>
    public static string NumberInOpeningOrder(string expression)
    {
        if (!Tokens.Matches(expression).Any(token => token.Groups["named"].Success))
        {
            return expression;
        }

        int opened = 0;
        return Tokens.Replace(expression, token =>
        {
            opened += token.Groups["named"].Success || token.Groups["unnamed"].Success ? 1 : 0;
            return token.Groups["unnamed"].Success ? string.Create(CultureInfo.InvariantCulture, $"(?<{opened}>") : token.Value;
        });
    }
}
