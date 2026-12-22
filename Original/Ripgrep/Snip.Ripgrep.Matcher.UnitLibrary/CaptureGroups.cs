using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites how an expression opens its capture groups, where .NET reads them otherwise than the regex crate and PCRE2 do.
/// </summary>
internal static class CaptureGroups
{
    private const string PythonOpening = "(?P<";

    // Escapes, character classes, comments and the start of a condition come first, so that no parenthesis in them counts.
    private static readonly Regex Tokens = new(
        @"\\.|\[\^?\]?(?:\\.|[^\]\\])*|\(\?\#[^)]*|\(\?\(|\(\?P<|(?<named>\(\?(?:<(?![=!])|'))|(?<unnamed>\((?!\?))",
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

    /// <summary>Writes PCRE2's <c>(?P&lt;name&gt;</c> as <c>(?&lt;name&gt;</c>, the only one of its spellings .NET knows.</summary>
    /// <param name="pattern">A pattern in PCRE2's syntax.</param>
    public static string TranslatePythonNames(string pattern) =>
        Tokens.Replace(pattern, token => token.Value == PythonOpening ? "(?<" : token.Value);

    /// <summary>Maps an offset in what <see cref="TranslatePythonNames"/> returned back into the pattern it was given.</summary>
    /// <param name="pattern">The pattern given.</param>
    /// <param name="offset">The offset in the translation.</param>
    public static int OffsetBeforeTranslation(string pattern, int offset) =>
        Tokens.Matches(pattern)
            .Where(token => token.Value == PythonOpening)
            .Aggregate(offset, (mapped, token) => token.Index + 2 < mapped ? mapped + 1 : mapped);
}
