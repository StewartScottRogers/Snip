using System.Text;
using System.Text.Unicode;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// jq's <c>@uri</c> and <c>@urid</c>: the input's text percent-encoded byte by byte, all but the unreserved
/// <c>A-Z a-z 0-9 - _ . ~</c>, and percent-decoded back into UTF-8 text.
/// </summary>
internal static class JqUriFormat
{
    private const string Unreserved = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_.~";

    /// <summary>Percent-encodes a value's text.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The encoded text.</returns>
    public static JqValue Encode(JqValue input, CancellationToken cancellation)
    {
        StringBuilder encoded = new();
        foreach (byte octet in Encoding.UTF8.GetBytes(JqTypeErrorText.ToText(input, cancellation)))
        {
            cancellation.ThrowIfCancellationRequested();
            encoded.Append(Unreserved.Contains((char)octet, StringComparison.Ordinal) ? ((char)octet).ToString() : $"%{octet:X2}");
        }

        return new JqString(encoded.ToString());
    }

    /// <summary>Percent-decodes a value's text, which must decode to valid UTF-8.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The decoded text.</returns>
    public static JqValue Decode(JqValue input, CancellationToken cancellation)
    {
        JqString text = new(JqTypeErrorText.ToText(input, cancellation));
        byte[] encoded = Encoding.UTF8.GetBytes(text.Value);
        List<byte> decoded = new(encoded.Length);
        for (int index = 0; index < encoded.Length; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            decoded.Add(encoded[index] == '%' ? Escaped(encoded, ref index, text) : encoded[index]);
        }

        byte[] bytes = [.. decoded];
        return Utf8.IsValid(bytes) ? new JqString(Encoding.UTF8.GetString(bytes)) : throw Invalid(text);
    }

    private static byte Escaped(byte[] encoded, ref int index, JqString text)
    {
        int high = index + 1 < encoded.Length ? HexDigit(encoded[index + 1]) : -1;
        int low = index + 2 < encoded.Length ? HexDigit(encoded[index + 2]) : -1;
        index += 2;
        return high < 0 || low < 0 ? throw Invalid(text) : (byte)((high << 4) | low);
    }

    private static int HexDigit(byte digit) => char.IsAsciiHexDigit((char)digit) ? Convert.ToInt32(((char)digit).ToString(), 16) : -1;

    private static Evaluator.Engine.JqError Invalid(JqString text) => JqTypeErrorText.For(text, "is not a valid uri encoding");
}
