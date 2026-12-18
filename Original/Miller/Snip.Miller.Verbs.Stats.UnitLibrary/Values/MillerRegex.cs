using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Compiles a field-name regex as Miller's <c>lib.CompileMillerRegex</c> does: <c>"..."</c> and
/// <c>/.../</c> quotes are stripped, and a trailing <c>i</c> after the closing quote makes the
/// match case-insensitive.
/// </summary>
internal static class MillerRegex
{
    private static readonly (string Quote, string Suffix, RegexOptions Options)[] QuotedForms =
    [
        ("\"", "\"", RegexOptions.None),
        ("/", "/", RegexOptions.None),
        ("\"", "\"i", RegexOptions.IgnoreCase),
        ("/", "/i", RegexOptions.IgnoreCase),
    ];

    /// <summary>Tries to compile a Miller regex.</summary>
    /// <param name="regexText">The regex as given on the command line.</param>
    /// <param name="regex">The compiled regex.</param>
    /// <param name="errorText">Go's complaint, as <see cref="GoRegexErrorText"/> words it, when it does not compile.</param>
    /// <returns><see langword="true"/> when it compiles.</returns>
    public static bool TryCompile(string regexText, out Regex regex, out string errorText)
    {
        (string pattern, RegexOptions options) = Unquote(regexText);
        try
        {
            regex = new Regex(pattern, options | RegexOptions.CultureInvariant);
            errorText = string.Empty;
            return true;
        }
        catch (RegexParseException exception)
        {
            regex = new Regex(string.Empty);
            errorText = GoRegexErrorText.Of(options == RegexOptions.IgnoreCase ? "(?i)" + pattern : pattern, exception);
            return false;
        }
    }

    private static (string Pattern, RegexOptions Options) Unquote(string regexText)
    {
        foreach ((string quote, string suffix, RegexOptions options) in QuotedForms)
        {
            if (regexText.Length > suffix.Length && regexText.StartsWith(quote, StringComparison.Ordinal) && regexText.EndsWith(suffix, StringComparison.Ordinal))
            {
                return (regexText[1..^suffix.Length], options);
            }
        }

        return (regexText, RegexOptions.None);
    }
}
