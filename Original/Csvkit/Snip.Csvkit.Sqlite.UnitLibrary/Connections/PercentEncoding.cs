using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>CPython 3.14's <c>urllib.parse</c> quoting, as SQLAlchemy's <c>engine/url.py</c> uses it.</summary>
internal static class PercentEncoding
{
    private const string NeverQuoted = "_.-~";

    /// <summary><c>unquote</c>: each <c>%XX</c> is a byte of UTF-8; what is not UTF-8 becomes U+FFFD, and a <c>%</c> without two hex digits stays.</summary>
    internal static string Unquote(string text)
    {
        StringBuilder unquoted = new();
        List<byte> bytes = [];
        int index = 0;
        while (index < text.Length)
        {
            if (IsEscape(text, index))
            {
                bytes.Add(byte.Parse(text.AsSpan(index + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
                index += 3;
                continue;
            }

            AppendDecoded(unquoted, bytes);
            unquoted.Append(text[index++]);
        }

        AppendDecoded(unquoted, bytes);
        return unquoted.ToString();
    }

    /// <summary><c>quote(text, safe)</c>: every byte of UTF-8 as <c>%XX</c> but ASCII letters, digits, <c>_.-~</c> and the safe characters.</summary>
    internal static string Quote(string text, string safe)
    {
        StringBuilder quoted = new();
        foreach (byte value in Encoding.UTF8.GetBytes(text))
        {
            char character = (char)value;
            if (char.IsAsciiLetterOrDigit(character) || NeverQuoted.Contains(character) || safe.Contains(character))
            {
                quoted.Append(character);
            }
            else
            {
                quoted.Append('%').Append(value.ToString("X2", CultureInfo.InvariantCulture));
            }
        }

        return quoted.ToString();
    }

    /// <summary><c>quote_plus(text)</c>: a space is <c>+</c>.</summary>
    internal static string QuotePlus(string text) => Quote(text, " ").Replace(' ', '+');

    /// <summary><c>parse_qsl(text)</c>: the pairs in order, without those that have no value.</summary>
    internal static IEnumerable<KeyValuePair<string, string>> ParseQuery(string text)
    {
        foreach (string pair in text.Split('&'))
        {
            string[] parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[1].Length > 0)
            {
                yield return KeyValuePair.Create(UnquotePlus(parts[0]), UnquotePlus(parts[1]));
            }
        }
    }

    private static string UnquotePlus(string text) => Unquote(text.Replace('+', ' '));

    private static bool IsEscape(string text, int index) =>
        text[index] == '%' && index + 2 < text.Length && char.IsAsciiHexDigit(text[index + 1]) && char.IsAsciiHexDigit(text[index + 2]);

    private static void AppendDecoded(StringBuilder text, List<byte> bytes)
    {
        text.Append(Encoding.UTF8.GetString([.. bytes]));
        bytes.Clear();
    }
}
