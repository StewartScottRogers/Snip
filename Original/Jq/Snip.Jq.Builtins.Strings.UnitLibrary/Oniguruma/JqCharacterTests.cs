namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// The character tests the pattern translation reads with, held once as delegates.
/// </summary>
internal static class JqCharacterTests
{
    /// <summary>Gets the test for an ASCII decimal digit.</summary>
    public static Func<char, bool> Digit { get; } = char.IsAsciiDigit;

    /// <summary>Gets the test for an ASCII hexadecimal digit.</summary>
    public static Func<char, bool> HexDigit { get; } = char.IsAsciiHexDigit;

    /// <summary>Gets the test for an ASCII letter.</summary>
    public static Func<char, bool> Letter { get; } = char.IsAsciiLetter;
}
