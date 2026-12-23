using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Compiles a field-name regex as Miller's <c>lib.CompileMillerRegex</c> does: <c>"..."</c> and
/// <c>/.../</c> quotes are stripped, and a trailing <c>i</c> after the closing quote makes the
/// match case-insensitive.
/// </summary>
internal static class MillerRegex
{
    private static readonly (string Quote, string Suffix, string Prefix)[] QuotedForms =
    [
        ("\"", "\"", string.Empty),
        ("/", "/", string.Empty),
        ("\"", "\"i", "(?i)"),
        ("/", "/i", "(?i)"),
    ];

    /// <summary>Tries to compile a Miller regex.</summary>
    /// <param name="regexText">The regex as given on the command line.</param>
    /// <param name="regex">The compiled regex.</param>
    /// <param name="errorText">Go's complaint when it does not compile, such as <c>error parsing regexp: missing closing ): `(`</c>.</param>
    /// <returns><see langword="true"/> when it compiles.</returns>
    public static bool TryCompile(string regexText, out Regex regex, out string errorText)
    {
        try
        {
            regex = new CompiledGoRegex(Unquote(regexText), GoRegexVersion.Go126);
            errorText = string.Empty;
            return true;
        }
        catch (GoRegexSyntaxException exception)
        {
            regex = new Regex(string.Empty);
            errorText = exception.Message;
            return false;
        }
    }

    private static string Unquote(string regexText)
    {
        foreach ((string quote, string suffix, string prefix) in QuotedForms)
        {
            if (regexText.Length > suffix.Length && regexText.StartsWith(quote, StringComparison.Ordinal) && regexText.EndsWith(suffix, StringComparison.Ordinal))
            {
                return prefix + regexText[1..^suffix.Length];
            }
        }

        return regexText;
    }
}
