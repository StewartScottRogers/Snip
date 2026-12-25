using System.Text;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// The errors path tracking raises when a filter's output is not the value at its path, with each value cut as
/// jq-1.8.2's <c>jv_dump_string_trunc</c> cuts it into a 30-byte buffer.
/// </summary>
internal static class JqPathErrors
{
    private const int BufferBytes = 30;
    private static readonly Dictionary<byte, string> Closers = new() { [(byte)'"'] = "\"", [(byte)'['] = "]", [(byte)'{'] = "}" };

    /// <summary>The error <c>path(f)</c> raises when an output of f is not the value at its path.</summary>
    public static JqError InvalidResult(JqValue result) => new($"Invalid path expression with result {Truncate(result)}");

    /// <summary>The error an index raises on a value that is not the value at the tracked path.</summary>
    public static JqError InvalidAccess(JqValue key, JqValue target) =>
        new($"Invalid path expression near attempt to access element {Truncate(key)} of {Truncate(target)}");

    /// <summary>The error <c>.[]</c> raises on a value that is not the value at the tracked path.</summary>
    public static JqError InvalidIteration(JqValue container) =>
        new($"Invalid path expression near attempt to iterate through {Truncate(container)}");

    /// <summary>
    /// Gets a value's compact JSON, or when longer than 29 bytes its first 25 bytes (26 for a number) cut back to a
    /// whole character, then <c>...</c> and the closing quote or bracket the text opened with.
    /// </summary>
    public static string Truncate(JqValue value)
    {
        byte[] dump = Encoding.UTF8.GetBytes(JqValueText.Beginning(value, BufferBytes));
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
