using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// jq's <c>@base64</c> and <c>@base64d</c>: the input's UTF-8 text in padded base64, and base64 decoded up to the
/// first <c>=</c>, its bytes read as UTF-8 with U+FFFD for each bad sequence.
/// </summary>
internal static class JqBase64Format
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

    /// <summary>Encodes a value's text as base64.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The base64 text.</returns>
    public static JqValue Encode(JqValue input, CancellationToken cancellation) => new JqString(Convert.ToBase64String(Encoding.UTF8.GetBytes(JqTypeErrorText.ToText(input, cancellation))));

    /// <summary>Decodes a value's text from base64.</summary>
    /// <param name="input">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The decoded text.</returns>
    public static JqValue Decode(JqValue input, CancellationToken cancellation)
    {
        JqString text = new(JqTypeErrorText.ToText(input, cancellation));
        List<byte> decoded = [];
        int code = 0;
        int sextets = 0;
        foreach (byte octet in Encoding.UTF8.GetBytes(text.Value).TakeWhile(octet => octet != '='))
        {
            int sextet = Alphabet.IndexOf((char)octet, StringComparison.Ordinal);
            code = (code << 6) | (sextet >= 0 ? sextet : throw JqTypeErrorText.For(text, "is not valid base64 data"));
            sextets = (sextets + 1) % 4;
            decoded.AddRange(sextets == 0 ? [(byte)(code >> 16), (byte)(code >> 8), (byte)code] : []);
        }

        decoded.AddRange(Tail(code, sextets, text));
        return new JqString(JqUtf8.Decode([.. decoded]));
    }

    private static byte[] Tail(int code, int sextets, JqString text) => sextets switch
    {
        3 => [(byte)(code >> 10), (byte)(code >> 2)],
        2 => [(byte)(code >> 4)],
        1 => throw JqTypeErrorText.For(text, "trailing base64 byte found"),
        _ => [],
    };
}
