using System.Text;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Turns values into the text jq's errors and string interpolation use.
/// </summary>
internal static class JqValueText
{
    private const int LongestUntruncatedDump = 29;
    private const int TruncatedPrefixBytes = 25;
    private static readonly JqDumpOptions Compact = new() { Pretty = false };

    /// <summary>
    /// Gets the compact JSON text of a value, as <c>tojson</c> gives it.
    /// </summary>
    public static string ToJson(JqValue value) => JqValueDumper.Dump(value, Compact);

    /// <summary>
    /// Gets a string's own text or any other value's compact JSON, as <c>tostring</c> and interpolation give it.
    /// </summary>
    public static string ToText(JqValue value) => value is JqString text ? text.Value : ToJson(value);

    /// <summary>
    /// Gets the name jq gives a value's kind: <c>null</c>, <c>boolean</c>, <c>number</c>, <c>string</c>, <c>array</c>
    /// or <c>object</c>.
    /// </summary>
    public static string KindName(JqValue value) => value.Kind.ToString().ToLowerInvariant();

    /// <summary>
    /// Describes a value as jq's type errors do: its kind and its compact JSON, cut to 25 bytes and <c>...</c> when
    /// longer than 29 bytes, as <c>number (1)</c> or <c>string ("aaaaaaaaaaaaaaaaaaaaaaaa...")</c>.
    /// </summary>
    public static string Describe(JqValue value)
    {
        byte[] dump = Encoding.UTF8.GetBytes(ToJson(value));
        string text = dump.Length > LongestUntruncatedDump
            ? JqUtf8.Decode(dump.AsSpan(0, TruncatedPrefixBytes)) + "..."
            : Encoding.UTF8.GetString(dump);
        return $"{KindName(value)} ({text})";
    }
}
