using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Verbs.Records;

/// <summary>
/// Compiles <c>grep</c>'s regex. Go's syntax decides what is refused, and the matching never backtracks, so, as in Go,
/// no pattern takes more than linear time over a record (ADR-0256).
/// </summary>
internal static class GrepRegex
{
    private const string MessagePrefix = "mlr: ";

    /// <summary>Compiles a pattern.</summary>
    /// <param name="pattern">The pattern, with <c>(?i)</c> in front to ignore case.</param>
    /// <param name="regex">The regex.</param>
    /// <param name="error">
    /// Why not, in Go's words: <c>error parsing regexp: missing closing ): `(`</c>. A pattern Go takes and .NET does not
    /// (<c>\p{Greek}</c>, <c>\Q</c>) is refused with .NET's words after Go's prefix, until BL-490.
    /// </param>
    /// <returns>Whether it compiled.</returns>
    public static bool TryCompile(string pattern, [NotNullWhen(true)] out Regex? regex, out string error)
    {
        regex = null;
        error = string.Empty;
        try
        {
            GoRegexSyntax.Check(pattern);
            regex = new Regex(pattern, RegexOptions.NonBacktracking | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);
            return true;
        }
        catch (MillerFormatException exception)
        {
            error = exception.Message[MessagePrefix.Length..];
        }
        catch (Exception exception) when (exception is RegexParseException or NotSupportedException)
        {
            error = "error parsing regexp: " + exception.Message;
        }

        return false;
    }
}
