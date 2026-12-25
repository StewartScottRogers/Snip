using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Values;

/// <summary>
/// Replaces the C-style backslash escapes of an argument as Miller's <c>lib.UnbackslashStringLiteral</c> does:
/// <c>\t</c> and its like, <c>\101</c>, <c>\x41</c>, <c>\u00e9</c> and <c>\U0001f600</c>. Any other escape, <c>\1</c>
/// among them, stays as written. A byte that is not UTF-8 stays that byte (ADR-0420), as in a DSL string literal.
/// </summary>
internal static class CStyleEscapes
{
    private const string Named = "abfnrtv\\'\"?";
    private const string NamedValues = "\a\b\f\n\r\t\v\\'\"?";

    // The last alternative takes an unknown escape whole, so that its second character starts no escape of its own.
    private static readonly Regex Escape = new(
        """\\(?:(?<named>[abfnrtv\\'"?])|(?<octal>[0-7]{3})|[xX](?<hex>[0-9a-fA-F]{2})|u(?<rune>[0-9a-fA-F]{4})|U(?<rune>[0-9a-fA-F]{8})|.)""",
        RegexOptions.CultureInvariant | RegexOptions.Singleline | RegexOptions.NonBacktracking);

    /// <summary>Replaces the escapes.</summary>
    /// <param name="text">The argument as given.</param>
    /// <returns>The text it stands for.</returns>
    public static string Replace(string text)
    {
        // The escapes are gathered as bytes first: \xc3\xa9 is one character.
        List<byte> bytes = new(text.Length);
        int end = 0;
        foreach (Match match in Escape.Matches(text))
        {
            bytes.AddRange(MillerTextEncoding.Instance.GetBytes(text[end..match.Index]));
            bytes.AddRange(BytesOf(match));
            end = match.Index + match.Length;
        }

        bytes.AddRange(MillerTextEncoding.Instance.GetBytes(text[end..]));
        return MillerTextEncoding.Instance.GetString([.. bytes]);
    }

    private static byte[] BytesOf(Match match)
    {
        if (match.Groups["named"].Success)
        {
            return [(byte)NamedValues[Named.IndexOf(match.Groups["named"].Value, StringComparison.Ordinal)]];
        }

        if (match.Groups["octal"].Success)
        {
            return [unchecked((byte)Convert.ToInt32(match.Groups["octal"].Value, 8))];
        }

        return match.Groups["hex"].Success
            ? [byte.Parse(match.Groups["hex"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)]
            : MillerTextEncoding.Instance.GetBytes(RuneText(match));
    }

    /// <summary>Gives the character of a <c>\u</c> or <c>\U</c> escape, or the escape as written when it names no character.</summary>
    private static string RuneText(Match match)
    {
        Group digits = match.Groups["rune"];
        return digits.Success && Rune.TryCreate(uint.Parse(digits.Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture), out Rune rune)
            ? rune.ToString()
            : match.Value;
    }
}
