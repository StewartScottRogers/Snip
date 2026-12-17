using System.Text;
using System.Text.RegularExpressions;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep 16.0.0's text for patterns its regex crate refuses: <c>rg: regex parse error:</c>, the joined
/// pattern, a caret under the part at fault and the reason. The joined pattern wraps each pattern as
/// <c>(?:...)</c> and joins them with <c>|</c>, as ripgrep shows it. The reason and caret for a pattern
/// .NET refuses come from <see cref="RegexFaultLocator"/>, which fd shares.
/// </summary>
internal static class RegexErrorText
{
    /// <summary>The text for a refusal the translation found, with the regex crate's own reason and spans.</summary>
    public static string Describe(string joined, RegexSyntaxException exception)
    {
        StringBuilder carets = new();
        foreach (Range span in exception.Spans)
        {
            (int start, int length) = span.GetOffsetAndLength(int.MaxValue);
            carets.Append(' ', start - carets.Length).Append('^', length);
        }

        return Format(joined, carets.ToString(), exception.Reason);
    }

    /// <summary>
    /// The text for a pattern .NET refuses: the regex crate's reason for the error kinds mapped, else .NET's
    /// own message without a caret line.
    /// </summary>
    /// <param name="joined">The joined pattern.</param>
    /// <param name="error">What .NET reported.</param>
    /// <param name="patternOffset">.NET's offset, mapped back into <paramref name="joined"/>.</param>
    /// <param name="message">.NET's message, used when the error kind is not mapped.</param>
    public static string Describe(string joined, RegexParseError error, int patternOffset, string message) =>
        RegexFaultLocator.Locate(joined, error, patternOffset) is { } fault
            ? Format(joined, new string(' ', fault.Start) + new string('^', fault.Length), fault.Reason)
            : $"rg: regex parse error:\n    {joined}\nerror: {message}\n";

    private static string Format(string joined, string carets, string reason) =>
        $"rg: regex parse error:\n    {joined}\n    {carets}\nerror: {reason}\n";
}
