using Snip.GoRegex;

namespace Snip.Miller.Dsl.Functions;

/// <summary>Compiles a regular expression a program works out, whose text may come from data.</summary>
internal static class PatternOfText
{
    /// <summary>Compiles a pattern, as Go's <c>regexp.Compile</c> does.</summary>
    /// <param name="pattern">The pattern, without Miller's delimiters.</param>
    /// <returns>The regular expression.</returns>
    /// <exception cref="GoRegexSyntaxException">Go refuses the pattern, as it does one with a byte that is not UTF-8.</exception>
    public static CompiledGoRegex Compile(string pattern)
    {
        int loneByte = MillerTextEncoding.IndexOfLoneByte(pattern);
        return loneByte < 0
            ? new CompiledGoRegex(pattern, GoRegexVersion.Go126)
            : throw new GoRegexSyntaxException("invalid UTF-8", pattern[loneByte..]);
    }
}
