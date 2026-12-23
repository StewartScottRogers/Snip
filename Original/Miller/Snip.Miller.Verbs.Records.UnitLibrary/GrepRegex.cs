using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Miller.Verbs.Records;

/// <summary>
/// Compiles <c>grep</c>'s regex as Go does, so no pattern takes more than linear time over a record (ADR-0263).
/// </summary>
internal static class GrepRegex
{
    /// <summary>Compiles a pattern.</summary>
    /// <param name="pattern">The pattern, with <c>(?i)</c> in front to ignore case.</param>
    /// <param name="regex">The regex.</param>
    /// <param name="error">Why not, in Go's words: <c>error parsing regexp: missing closing ): `(`</c>.</param>
    /// <returns>Whether it compiled.</returns>
    public static bool TryCompile(string pattern, [NotNullWhen(true)] out Regex? regex, out string error)
    {
        try
        {
            regex = new CompiledGoRegex(pattern, GoRegexVersion.Go126);
            error = string.Empty;
            return true;
        }
        catch (GoRegexSyntaxException exception)
        {
            regex = null;
            error = exception.Message;
            return false;
        }
    }
}
