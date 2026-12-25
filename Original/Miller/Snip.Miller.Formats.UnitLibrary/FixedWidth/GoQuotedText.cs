using System.Globalization;
using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>Quotes text as Go's <c>strconv.Quote</c> does, for the errors Miller passes on.</summary>
internal static class GoQuotedText
{
    private const string EscapedCharacters = "\"\\\a\b\f\n\r\t\v";
    private const string EscapeLetters = "\"\\abfnrtv";

    private static readonly UnicodeCategory[] NotPrintable =
    [
        UnicodeCategory.Control,
        UnicodeCategory.Format,
        UnicodeCategory.LineSeparator,
        UnicodeCategory.OtherNotAssigned,
        UnicodeCategory.ParagraphSeparator,
        UnicodeCategory.PrivateUse,
        UnicodeCategory.SpaceSeparator,
    ];

    /// <summary>Quotes the text: double quotes around it, <c>"</c> and <c>\</c> escaped, and characters Go does not print as <c>\t</c>, <c>\x01</c>, <c>\u0085</c> or <c>\U000e0001</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (string character in MillerTextEncoding.Characters(text))
        {
            quoted.Append(MillerTextEncoding.IsLoneByte(character[0]) ? $"\\x{(byte)character[0]:x2}" : Escape(Rune.GetRuneAt(character, 0)));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(Rune character)
    {
        int named = character.IsBmp ? EscapedCharacters.IndexOf((char)character.Value, StringComparison.Ordinal) : -1;
        if (named >= 0)
        {
            return "\\" + EscapeLetters[named];
        }

        return character.Value != ' ' && NotPrintable.Contains(Rune.GetUnicodeCategory(character))
            ? EscapeByNumber(character.Value)
            : character.ToString();
    }

    private static string EscapeByNumber(int code) => code switch
    {
        < 0x80 => "\\x" + code.ToString("x2", CultureInfo.InvariantCulture),
        < 0x10000 => "\\u" + code.ToString("x4", CultureInfo.InvariantCulture),
        _ => "\\U" + code.ToString("x8", CultureInfo.InvariantCulture),
    };
}
