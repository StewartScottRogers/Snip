using System.Text.RegularExpressions;

namespace Snip.Fd.Filters;

/// <summary>
/// .NET's regex engine refused the translation of a pattern the translation itself let through: .NET's
/// error kind and the offset it reported, mapped back into the pattern as given.
/// </summary>
public sealed class RegexEngineException : FormatException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="parseError">What .NET reported.</param>
    /// <param name="patternOffset">.NET's offset, mapped back into the pattern as given.</param>
    /// <param name="innerException">.NET's own exception.</param>
    public RegexEngineException(RegexParseError parseError, int patternOffset, RegexParseException innerException)
        : base(innerException?.Message, innerException)
    {
        ParseError = parseError;
        PatternOffset = patternOffset;
    }

    /// <summary>What .NET reported.</summary>
    public RegexParseError ParseError { get; }

    /// <summary>.NET's offset into the translated expression, mapped back into the pattern as given.</summary>
    public int PatternOffset { get; }
}
