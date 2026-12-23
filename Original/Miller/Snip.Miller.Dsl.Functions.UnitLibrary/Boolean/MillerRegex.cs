using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Snip.GoRegex;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Compiles a regular expression with Miller's own syntax on top (<c>CompileMillerRegex</c> in
/// mlr 6.24.0's <c>pkg/lib/regex.go</c>): <c>"a.*b"</c> and <c>/a.*b/</c> compile <c>a.*b</c>, and
/// <c>"a.*b"i</c> and <c>/a.*b/i</c> compile it case-insensitively.
/// </summary>
internal static class MillerRegex
{
    private const int CacheLimit = 1000;

    private static readonly ConcurrentDictionary<string, Regex> Cache = new(StringComparer.Ordinal);

    /// <summary>Compiles <paramref name="millerRegex"/>.</summary>
    /// <param name="millerRegex">The regex as the program gives it, with any Miller quotes or slashes.</param>
    /// <returns>The compiled regex.</returns>
    /// <exception cref="MillerRegexParseException">The regex does not parse; the message is Miller's.</exception>
    public static Regex Compile(string millerRegex)
    {
        string pattern = ToPattern(millerRegex);
        if (Cache.TryGetValue(pattern, out Regex? cached))
        {
            return cached;
        }

        Regex regex = Parse(pattern);
        if (Cache.Count < CacheLimit)
        {
            Cache.TryAdd(pattern, regex);
        }

        return regex;
    }

    /// <summary>Gives the pattern Go compiles for <paramref name="millerRegex"/>.</summary>
    /// <param name="millerRegex">The regex as the program gives it.</param>
    /// <returns>The pattern, with <c>(?i)</c> in front for a case-insensitive one.</returns>
    internal static string ToPattern(string millerRegex)
    {
        if (millerRegex.Length < 2)
        {
            return millerRegex;
        }

        return Unwrap(millerRegex, '"') ?? Unwrap(millerRegex, '/') ?? millerRegex;
    }

    private static string? Unwrap(string millerRegex, char delimiter)
    {
        if (millerRegex[0] != delimiter)
        {
            return null;
        }

        if (millerRegex[^1] == delimiter)
        {
            return millerRegex[1..^1];
        }

        return millerRegex.EndsWith(delimiter + "i", StringComparison.Ordinal) ? "(?i)" + millerRegex[1..^2] : null;
    }

    private static Regex Parse(string pattern)
    {
        try
        {
            return new CompiledGoRegex(pattern, GoRegexVersion.Go126);
        }
        catch (GoRegexSyntaxException exception)
        {
            throw new MillerRegexParseException("mlr: " + exception.Message, exception);
        }
    }
}
