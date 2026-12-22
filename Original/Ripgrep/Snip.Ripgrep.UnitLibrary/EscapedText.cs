using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep;

/// <summary>Reads the escape sequences of <c>--context-separator</c>, <c>--field-match-separator</c> and <c>--field-context-separator</c>.</summary>
internal static class EscapedText
{
    private static readonly Regex Escape = new(@"\\(?:x(?<hex>[0-9A-Fa-f]{2})|(?<single>[0nrt\\]))", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    /// <summary>
    /// The bytes the text stands for: <c>\0</c>, <c>\n</c>, <c>\r</c>, <c>\t</c>, <c>\\</c> and <c>\xNN</c> are one byte
    /// each. A backslash before anything else is itself.
    /// </summary>
    /// <param name="text">The option's value.</param>
    public static byte[] Unescape(string text)
    {
        List<byte> bytes = [];
        int copiedTo = 0;
        foreach (Match escape in Escape.Matches(text))
        {
            bytes.AddRange(Encoding.UTF8.GetBytes(text[copiedTo..escape.Index]));
            bytes.Add(escape.Groups["hex"].Success
                ? byte.Parse(escape.Groups["hex"].ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)
                : Single(escape.Groups["single"].ValueSpan[0]));
            copiedTo = escape.Index + escape.Length;
        }

        bytes.AddRange(Encoding.UTF8.GetBytes(text[copiedTo..]));
        return [.. bytes];
    }

    private static byte Single(char letter) => "\0\n\r\t\\"u8["0nrt\\".IndexOf(letter, StringComparison.Ordinal)];
}
