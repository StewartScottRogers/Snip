using System.Globalization;
using System.Text;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>Python's <c>repr()</c> of a <c>bytes</c> object (CPython 3.14 <c>Objects/bytesobject.c</c>, <c>PyBytes_Repr</c>).</summary>
internal static class PythonBytes
{
    /// <summary>
    /// <c>b'...'</c>, or <c>b"..."</c> when the bytes hold a single quote and no double quote: the quote and
    /// backslash escaped, tab, newline and carriage return as <c>\t</c>, <c>\n</c> and <c>\r</c>, other bytes below
    /// 0x20 or from 0x7F as <c>\xhh</c>.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The representation.</returns>
    public static string Repr(byte[] bytes)
    {
        char quote = bytes.Contains((byte)'\'') && !bytes.Contains((byte)'"') ? '"' : '\'';
        StringBuilder builder = new StringBuilder("b").Append(quote);
        foreach (byte value in bytes)
        {
            builder.Append(Escape(value, quote));
        }

        return builder.Append(quote).ToString();
    }

    private static readonly Dictionary<byte, string> NamedEscapes = new()
    {
        [(byte)'\\'] = "\\\\",
        [(byte)'\t'] = "\\t",
        [(byte)'\n'] = "\\n",
        [(byte)'\r'] = "\\r",
    };

    private static string Escape(byte value, char quote)
    {
        if (NamedEscapes.TryGetValue(value, out string? named))
        {
            return named;
        }

        if (value < 0x20 || value >= 0x7F)
        {
            return string.Create(CultureInfo.InvariantCulture, $"\\x{value:x2}");
        }

        return value == quote ? "\\" + quote : ((char)value).ToString();
    }
}
