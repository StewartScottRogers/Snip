using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// Compiles a regex a verb takes on the command line as Go's <c>lib.CompileMillerRegex</c> does: an outer pair of
/// <c>"</c> or <c>/</c> is dropped, and a trailing <c>i</c> after the closing one ignores case. Matching takes time in
/// proportion to the text, as Go's does, whatever the pattern; what that rules out (lookarounds, backreferences), Go refuses too.
/// </summary>
public static class MillerRegex
{
    /// <summary>Compiles <paramref name="pattern"/>, in the construct step of a verb.</summary>
    /// <param name="verb">The verb, for the message.</param>
    /// <param name="pattern">The pattern as given.</param>
    /// <returns>The regex.</returns>
    /// <exception cref="VerbStoppedException">The pattern does not compile: <c>mlr {verb}: cannot compile regex [{pattern}]</c>.</exception>
    public static Regex Compile(string verb, string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        try
        {
            return new Regex(Unwrap(pattern), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            throw new VerbStoppedException($"mlr {verb}: cannot compile regex [{pattern}]\n", exception);
        }
    }

    /// <summary>Drops the outer quotes or slashes, turning a trailing <c>i</c> into <c>(?i)</c>.</summary>
    /// <remarks>Go slices <c>"i</c> and <c>/i</c> out of range and panics; here a pattern too short to hold a body between its delimiters is compiled as given.</remarks>
    private static string Unwrap(string pattern)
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
