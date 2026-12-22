using System.Text.RegularExpressions;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The escape sequences fzf 0.76.0 takes out of preview text, <c>nextAnsiEscapeSequence</c> in <c>src/ansi.go</c>: control
/// sequences and character set choices, operating system commands ended by BEL or ST, any other escape with the character
/// after it, shift out and shift in, and a character with the backspace that erases it.
/// </summary>
internal static class FzfPreviewEscapes
{
    private const string AnyCharacter = "(?:[\ud800-\udbff][\udc00-\udfff]|.)";

    private static readonly Regex Sequence = new(
        @"\x1b[\\\[()][0-9;:?]*[a-zA-Z@]"
        + @"|\x1b\][0-9]+[;:][^\x00-\x1f][^\x07\x1b]*(?:\x1b\\|\x07)|\x1b\]8;;\x1b"
        + @"|\x1b" + AnyCharacter + @"|[\x0e\x0f]|" + AnyCharacter + @"\x08",
        RegexOptions.CultureInvariant);

    /// <summary>The escape sequences of <paramref name="text"/>, in order.</summary>
    public static IEnumerable<Match> In(string text) => Sequence.Matches(text);

    /// <summary><paramref name="text"/> without its escape sequences.</summary>
    public static string Strip(string text) => Sequence.Replace(text, string.Empty);
}
