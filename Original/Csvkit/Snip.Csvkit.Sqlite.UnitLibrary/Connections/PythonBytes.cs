using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>Python's <c>bytes</c>, which <c>sqlite3</c> gives for a BLOB.</summary>
internal static class PythonBytes
{
    private static readonly Dictionary<char, string> NamedEscapes = new() { ['\t'] = @"\t", ['\n'] = @"\n", ['\r'] = @"\r", ['\\'] = @"\\" };

    /// <summary>
    /// <c>str(bytes)</c>, which is its <c>repr()</c> (CPython 3.14.0 <c>Objects/bytesobject.c</c>, <c>PyBytes_Repr</c>):
    /// in double quotes only when it holds a single quote and no double quote.
    /// </summary>
    internal static string Repr(ReadOnlySpan<byte> bytes)
    {
        char quote = bytes.Contains((byte)'\'') && !bytes.Contains((byte)'"') ? '"' : '\'';
        StringBuilder text = new("b" + quote);
        foreach (byte value in bytes)
        {
            text.Append(ReprOf((char)value, quote));
        }

        return text.Append(quote).ToString();
    }

    private static string ReprOf(char character, char quote)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        if (character == quote)
        {
            return @"\" + quote;
        }

        return character is >= ' ' and < '\x7F' ? character.ToString() : string.Create(CultureInfo.InvariantCulture, $"\\x{(int)character:x2}");
    }
}
