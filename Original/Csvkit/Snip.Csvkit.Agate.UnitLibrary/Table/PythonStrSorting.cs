using System.Text;

namespace Snip.Csvkit.Agate.Table;

/// <summary>The Python <c>str</c> behaviour csvsort's ordering depends on: <c>str.upper</c> and comparison by code point.</summary>
public static class PythonStrSorting
{
    /// <summary>
    /// The unconditional full upper-case mappings of Unicode's <c>SpecialCasing.txt</c> that <c>str.upper</c>
    /// applies and .NET's simple mapping does not: the sharp s, the Latin, Armenian and Greek letters with no
    /// single upper-case form, and the Latin and Armenian ligatures.
    /// </summary>
    private static readonly Dictionary<int, string> FullUpperCase = new()
    {
        [0x00DF] = "SS",
        [0x0149] = "\u02BCN",
        [0x01F0] = "J\u030C",
        [0x0390] = "\u0399\u0308\u0301",
        [0x03B0] = "\u03A5\u0308\u0301",
        [0x0587] = "\u0535\u0552",
        [0x1E96] = "H\u0331",
        [0x1E97] = "T\u0308",
        [0x1E98] = "W\u030A",
        [0x1E99] = "Y\u030A",
        [0x1E9A] = "A\u02BE",
        [0xFB00] = "FF",
        [0xFB01] = "FI",
        [0xFB02] = "FL",
        [0xFB03] = "FFI",
        [0xFB04] = "FFL",
        [0xFB05] = "ST",
        [0xFB06] = "ST",
        [0xFB13] = "\u0544\u0546",
        [0xFB14] = "\u0544\u0535",
        [0xFB15] = "\u0544\u053B",
        [0xFB16] = "\u054E\u0546",
        [0xFB17] = "\u0544\u053D",
    };

    /// <summary><c>str.upper()</c>: each code point's full upper-case mapping where it has one, else its simple one.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The upper-cased text.</returns>
    public static string Upper(string text)
    {
        StringBuilder builder = new(text.Length);
        foreach (Rune rune in text.EnumerateRunes())
        {
            builder.Append(FullUpperCase.TryGetValue(rune.Value, out string? full) ? full : Rune.ToUpperInvariant(rune).ToString());
        }

        return builder.ToString();
    }

    /// <summary>
    /// Compares two strings by code point, as Python compares <c>str</c>: UTF-16 order, except that a surrogate
    /// (part of a code point past U+FFFF) sorts after every other code unit.
    /// </summary>
    /// <param name="left">The left string.</param>
    /// <param name="right">The right string.</param>
    /// <returns>Negative, zero or positive.</returns>
    public static int CompareCodePoints(string left, string right)
    {
        int length = Math.Min(left.Length, right.Length);
        for (int index = 0; index < length; index++)
        {
            if (left[index] != right[index])
            {
                return CodePointOrder(left[index]).CompareTo(CodePointOrder(right[index]));
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    /// <summary>Moves the surrogates (U+D800 to U+DFFF) above U+FFFF and U+E000 to U+FFFF down to fill their place.</summary>
    private static int CodePointOrder(char unit) => unit switch
    {
        >= '\uE000' => unit - 0x800,
        >= '\uD800' => unit + 0x2000,
        _ => unit,
    };
}
