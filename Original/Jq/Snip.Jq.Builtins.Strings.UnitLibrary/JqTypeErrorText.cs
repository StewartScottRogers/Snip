using System.Text;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// builtin.c's <c>type_error</c>: a jq error naming a value by its kind and its compact JSON, cut as jq-1.8.2's
/// <c>jv_dump_string_trunc</c> cuts it into a 30-byte buffer, then what cannot be done with it.
/// </summary>
internal static class JqTypeErrorText
{
    private const int BufferBytes = 30;
    private static readonly JqDumpOptions Compact = new() { Pretty = false };
    private static readonly Dictionary<byte, string> Closers = new() { [(byte)'"'] = "\"", [(byte)'['] = "]", [(byte)'{'] = "}" };

    /// <summary>Gets the error <c>KIND (JSON) MESSAGE</c>, as <c>number (1) is not a string</c>.</summary>
    /// <param name="value">The value the error names.</param>
    /// <param name="message">What cannot be done with it.</param>
    /// <returns>The error to throw.</returns>
    public static JqError For(JqValue value, string message)
    {
        return new JqError($"{value.Kind.ToString().ToLowerInvariant()} ({Truncate(value)}) {message}");
    }

    /// <summary>Gets a value's compact JSON text, as <c>tojson</c> gives it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>Its compact JSON.</returns>
    public static string ToJson(JqValue value, CancellationToken cancellation = default) => JqValueDumper.Dump(value, Compact, cancellation);

    /// <summary>Gets a string's own text or any other value's compact JSON, as <c>tostring</c> gives it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>Its text.</returns>
    public static string ToText(JqValue value, CancellationToken cancellation = default) => value is JqString text ? text.Value : ToJson(value, cancellation);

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
