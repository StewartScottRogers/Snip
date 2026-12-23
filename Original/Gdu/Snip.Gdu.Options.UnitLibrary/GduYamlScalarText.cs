using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// A string as yaml.v3 writes it: plain when it reads back as itself, else quoted. A line break is written as an escape
/// inside double quotes, where yaml.v3 writes a block scalar, because <see cref="GduYamlReader"/> reads no block scalars.
/// </summary>
internal static class GduYamlScalarText
{
    private static readonly Dictionary<int, string> NamedEscapes = new()
    {
        [0x00] = "\\0",
        [0x07] = "\\a",
        [0x08] = "\\b",
        [0x09] = "\\t",
        [0x0a] = "\\n",
        [0x0b] = "\\v",
        [0x0c] = "\\f",
        [0x0d] = "\\r",
        [0x1b] = "\\e",
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        [0x85] = "\\N",
        [0x2028] = "\\L",
        [0x2029] = "\\P",
    };

    // yaml.v3 holds nothing above U+FFFF printable, nor the byte order mark; the line separators are left out as they break a line.
    private static readonly (int First, int Last)[] PrintableRanges = [(0x20, 0x7e), (0xa0, 0x2027), (0x202a, 0xfefe), (0xff00, 0xfffd)];

    private static readonly string[] MeaningfulStarts = ["- ", "? ", "---", "..."];

    /// <summary>The scalar for <paramref name="text"/>.</summary>
    public static string Format(string text)
    {
        if (IsReadAsAnotherType(text) || !text.EnumerateRunes().All(IsPrintable))
        {
            return DoubleQuoted(text);
        }

        return HasMeaningAtItsStart(text) || HasMeaningWithin(text) ? $"'{text.Replace("'", "''", StringComparison.Ordinal)}'" : text;
    }

    // YAML 1.1 readers take more texts for a bool or a number (12:30 is 750), and yaml.v3 writes for them too.
    private static bool IsReadAsAnotherType(string text) =>
        !GduYamlDecoder.IsStringWhenPlain(text) || GduYamlDecoder.IsBool(text) || IsBase60(text);

    // [-+]?[0-9][0-9_]*(:[0-5]?[0-9])+(\.[0-9_]*)?
    private static bool IsBase60(string text)
    {
        string[] halves = WithoutSign(text).Split('.', 2);
        return IsBase60Whole(halves[0].Split(':')) && HasOnlyDigitsAndUnderscores(string.Concat(halves.Skip(1)));
    }

    private static bool IsBase60Whole(string[] parts) =>
        parts.Length > 1
        && char.IsAsciiDigit(parts[0].FirstOrDefault())
        && HasOnlyDigitsAndUnderscores(parts[0])
        && parts.Skip(1).All(IsSixtieth);

    private static string WithoutSign(string text) => text[0] is '-' or '+' ? text[1..] : text;

    private static bool HasOnlyDigitsAndUnderscores(string text) => text.All(character => char.IsAsciiDigit(character) || character == '_');

    private static bool IsSixtieth(string part) =>
        part.Length is 1 or 2 && part.All(char.IsAsciiDigit) && (part.Length == 1 || part[0] <= '5');

    private static bool HasMeaningAtItsStart(string text) =>
        " #,[]{}&*!|>'\"%@`".Contains(text[0], StringComparison.Ordinal)
        || text == "-"
        || text == "?"
        || MeaningfulStarts.Any(start => text.StartsWith(start, StringComparison.Ordinal));

    private static bool HasMeaningWithin(string text) =>
        text[^1] is ' ' or ':' || text.Contains(": ", StringComparison.Ordinal) || text.Contains(" #", StringComparison.Ordinal);

    private static string DoubleQuoted(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (Rune rune in text.EnumerateRunes())
        {
            quoted.Append(NamedEscapes.TryGetValue(rune.Value, out string? named) ? named : PlainOrNumbered(rune));
        }

        return quoted.Append('"').ToString();
    }

    private static string PlainOrNumbered(Rune rune)
    {
        if (IsPrintable(rune))
        {
            return rune.ToString();
        }

        string format = rune.Value switch
        {
            <= 0xff => "\\x{0:X2}",
            <= 0xffff => "\\u{0:X4}",
            _ => "\\U{0:X8}",
        };
        return string.Format(CultureInfo.InvariantCulture, format, rune.Value);
    }

    private static bool IsPrintable(Rune rune) => PrintableRanges.Any(range => rune.Value >= range.First && rune.Value <= range.Last);
}
