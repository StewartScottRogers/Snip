using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Turns values into the text jq's errors and string interpolation use.
/// </summary>
internal static class JqValueText
{
    private static readonly JqDumpOptions Compact = new() { Pretty = false };

    /// <summary>Gets the beginning of a value's compact JSON, for a message that shows no more of it.</summary>
    public static string Beginning(JqValue value, int length) => JqValueDumper.Dump(value, Compact, enough: length);

    /// <summary>
    /// Gets the compact JSON text of a value, as <c>tojson</c> gives it.
    /// </summary>
    public static string ToJson(JqValue value, CancellationToken cancellation = default) => JqValueDumper.Dump(value, Compact, cancellation);

    /// <summary>
    /// Gets a string's own text or any other value's compact JSON, as <c>tostring</c> and interpolation give it.
    /// </summary>
    public static string ToText(JqValue value, CancellationToken cancellation = default) => value is JqString text ? text.Value : ToJson(value, cancellation);

    /// <summary>
    /// Gets the name jq gives a value's kind: <c>null</c>, <c>boolean</c>, <c>number</c>, <c>string</c>, <c>array</c>
    /// or <c>object</c>.
    /// </summary>
    public static string KindName(JqValue value) => value.Kind.ToString().ToLowerInvariant();

    /// <summary>
    /// Describes a value as jq's type errors do: its kind and its compact JSON cut as <c>jv_dump_string_trunc</c> cuts it
    /// into 30 bytes, as <c>number (1)</c> or <c>string ("aaaaaaaaaaaaaaaaaaaaaaaa...")</c>.
    /// </summary>
    public static string Describe(JqValue value) => $"{KindName(value)} ({Paths.JqPathErrors.Truncate(value)})";
}
