using System.Globalization;
using System.Text;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Writes a text in double quotes as mlr's YAML library does (<c>emitterc.go</c> of <c>go.yaml.in/yaml/v3</c> 3.0.6, MIT licence).</summary>
internal static class YamlDoubleQuotedText
{
    private const string Escaped = "\0\a\b\t\n\v\f\r\u001b\"\\\u0085\u00a0\u2028\u2029";
    private const string EscapeLetters = "0abtnvfre\"\\N_LP";

    /// <summary>Quotes a text.</summary>
    /// <param name="text">The text, with no lone surrogate.</param>
    /// <returns>The text in double quotes.</returns>
    public static string Quote(string text)
    {
        // The library looks for the byte order mark at the start of the text whichever character it is at, so such a text is escaped whole.
        bool escapesAll = text.StartsWith(YamlCharacters.ByteOrderMark);
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(escapesAll || NeedsEscape(rune) ? "\\" + EscapeOf(rune.Value) : rune.ToString());
        }

        return quoted.Append('"').ToString();
    }

    private static bool NeedsEscape(Rune rune) =>
        !rune.IsBmp || !YamlCharacters.IsPrintable((char)rune.Value) || YamlCharacters.IsBreak((char)rune.Value) || rune.Value is '"' or '\\';

    private static string EscapeOf(int codePoint) => codePoint switch
    {
        > char.MaxValue => "U" + codePoint.ToString("X8", CultureInfo.InvariantCulture),
        _ when Escaped.Contains((char)codePoint, StringComparison.Ordinal) => EscapeLetters[Escaped.IndexOf((char)codePoint, StringComparison.Ordinal)].ToString(),
        > 0xFF => "u" + codePoint.ToString("X4", CultureInfo.InvariantCulture),
        _ => "x" + codePoint.ToString("X2", CultureInfo.InvariantCulture),
    };
}
