using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Compiles a regex a verb takes on the command line as Go's <c>lib.CompileMillerRegex</c> does: an
/// outer pair of <c>"</c> or <c>/</c> is dropped, and a trailing <c>i</c> after the closing one makes it
/// case-insensitive.
/// </summary>
internal static class MillerRegex
{
    /// <summary>Compiles <paramref name="pattern"/>.</summary>
    /// <param name="verb">The verb, for the message.</param>
    /// <param name="pattern">The pattern as given.</param>
    /// <returns>The regex.</returns>
    /// <exception cref="VerbConstructionException">The pattern does not compile: <c>mlr {verb}: cannot compile regex [{pattern}]</c>.</exception>
    public static Regex Compile(string verb, string pattern)
    {
        try
        {
            return new CompiledGoRegex(Unwrap(pattern), GoRegexVersion.Go126);
        }
        catch (GoRegexSyntaxException exception)
        {
            throw new VerbConstructionException($"mlr {verb}: cannot compile regex [{pattern}]", exception);
        }
    }

    /// <summary>Drops the outer quotes or slashes, turning a trailing <c>i</c> into <c>(?i)</c>.</summary>
    /// <param name="pattern">The pattern as given.</param>
    /// <returns>The pattern to compile.</returns>
    /// <remarks>
    /// Go slices <c>"i</c> and <c>/i</c> out of range and panics; here a pattern too short to hold a body
    /// between its delimiters is compiled as given.
    /// </remarks>
    public static string Unwrap(string pattern)
    {
        if (pattern.Length >= 2 && IsWrapped(pattern, string.Empty))
        {
            return pattern[1..^1];
        }

        return pattern.Length >= 3 && IsWrapped(pattern, "i") ? "(?i)" + pattern[1..^2] : pattern;
    }

    private static bool IsWrapped(string pattern, string suffix) =>
        (pattern.StartsWith('"') && pattern.EndsWith("\"" + suffix, StringComparison.Ordinal)) ||
        (pattern.StartsWith('/') && pattern.EndsWith("/" + suffix, StringComparison.Ordinal));
}
