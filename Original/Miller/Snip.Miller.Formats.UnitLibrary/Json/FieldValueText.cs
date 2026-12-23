using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Gives the text a format without nesting (DKVP, NIDX, CSV, TSV, XTAB, PPRINT, box, Markdown) writes for a field's
/// value, as mlr 6.24.0 does: a map or an array is its multi-line JSON, whatever the JSON output options say. Such a
/// field reaches a writer when nothing flattened the record first, as with <c>tee</c>, <c>emitf</c> and
/// <c>--no-auto-flatten</c>.
/// </summary>
internal static class FieldValueText
{
    /// <summary>Gives a field value's text, before any quoting or escaping the format adds.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Multi-line JSON for a map or an array, the value's output text otherwise.</returns>
    public static string Of(MillerValue value) => JsonValueWriter.IsCollection(value) ? JsonText.Write(value, multiLine: true) : value.OutputText;
}
