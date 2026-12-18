using System.Text.RegularExpressions;
using Snip.Jq.Evaluator.Engine;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// The <c>Regex failure: MESSAGE</c> errors jq-1.8.2 raises when Oniguruma will not compile a pattern, with
/// Oniguruma's own message for each mistake .NET's parser also catches.
/// </summary>
internal static class JqRegexFailure
{
    private static readonly Dictionary<RegexParseError, string> Messages = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = "end pattern with unmatched parenthesis",
        [RegexParseError.InsufficientOpeningParentheses] = "unmatched close parenthesis",
        [RegexParseError.UnterminatedBracket] = "premature end of char-class",
        [RegexParseError.ReversedCharacterRange] = "empty range in char class",
        [RegexParseError.UnescapedEndingBackslash] = "end pattern at escape",
        [RegexParseError.QuantifierAfterNothing] = "target of repeat operator is not specified",
        [RegexParseError.ReversedQuantifierRange] = "upper is smaller than lower in repeat range",
        [RegexParseError.UndefinedNumberedReference] = "invalid backref number/name",
        [RegexParseError.AlternationHasUndefinedReference] = "invalid backref number/name",
        [RegexParseError.ShorthandClassInCharacterRange] = "char-class value at end of range",
        [RegexParseError.MissingControlCharacter] = "end pattern at control",
    };

    /// <summary>Gets the error for an Oniguruma message.</summary>
    /// <param name="message">Oniguruma's message, as <c>invalid group name &lt;1&gt;</c>.</param>
    /// <returns>The error to throw.</returns>
    public static JqError Of(string message) => new($"Regex failure: {message}");

    /// <summary>
    /// Gets the error for a pattern .NET would not parse: Oniguruma's message for the same mistake, or for a mistake
    /// with no counterpart, <c>invalid pattern</c> and .NET's name for it.
    /// </summary>
    /// <param name="exception">.NET's parse error.</param>
    /// <returns>The error to throw.</returns>
    public static JqError Of(RegexParseException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Of(Messages.GetValueOrDefault(exception.Error) ?? $"invalid pattern ({exception.Error})");
    }
}
