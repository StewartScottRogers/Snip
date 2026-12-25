using System.Text;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>type_error</c> naming of a value: its kind, then its compact JSON cut as
/// <c>jv_dump_string_trunc</c> cuts it into a 30-byte buffer, as <c>string ("a")</c>.
/// </summary>
internal static class JqValueDescription
{
    private const int BufferBytes = 30;
    private static readonly JqDumpOptions Compact = new() { Pretty = false };
    private static readonly Dictionary<byte, string> Closers = new() { [(byte)'"'] = "\"", [(byte)'['] = "]", [(byte)'{'] = "}" };

    /// <summary>Gets <c>KIND (JSON)</c> for a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The description.</returns>
    public static string Describe(JqValue value) => $"{value.Kind.ToString().ToLowerInvariant()} ({Truncate(value)})";

    private static string Truncate(JqValue value)
    {
        byte[] dump = Encoding.UTF8.GetBytes(JqValueDumper.Dump(value, Compact, enough: BufferBytes));
        if (dump.Length < BufferBytes)
        {
            return Encoding.UTF8.GetString(dump);
        }

        string closer = Closers.GetValueOrDefault(dump[0], string.Empty);
        int length = BufferBytes - 4 - closer.Length;
        while ((dump[length] & 0xC0) == 0x80)
        {
            length--;
        }

        return Encoding.UTF8.GetString(dump, 0, length) + "..." + closer;
    }
}
