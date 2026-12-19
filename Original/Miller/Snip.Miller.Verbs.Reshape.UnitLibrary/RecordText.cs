using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// A value or a record as text, as Go Miller's <c>Mlrval.String()</c> and <c>GetKeysJoined</c> /
/// <c>GetValuesJoined</c> give it: a scalar is its output text, a map or an array is Miller's
/// multi-line JSON.
/// </summary>
internal static class RecordText
{
    /// <summary>Gives a value's text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its output text, or Miller's JSON for a map or an array.</returns>
    public static string Of(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array
        ? MillerJsonText.Encode(value)
        : value.OutputText;

    /// <summary>Joins the record's field names with commas, leaving one field out.</summary>
    /// <param name="record">The record.</param>
    /// <param name="except">The field to leave out, or <see langword="null"/>.</param>
    /// <returns>The joined names.</returns>
    public static string NamesJoined(MillerMap record, string? except) =>
        string.Join(',', record.Names.Where(name => name != except));

    /// <summary>Joins the record's values' text with commas, leaving one field out.</summary>
    /// <param name="record">The record.</param>
    /// <param name="except">The field to leave out, or <see langword="null"/>.</param>
    /// <returns>The joined values.</returns>
    public static string ValuesJoined(MillerMap record, string? except)
    {
        StringBuilder joined = new();
        foreach (KeyValuePair<string, MillerValue> field in record.Where(field => field.Key != except))
        {
            joined.Append(joined.Length == 0 ? string.Empty : ",").Append(Of(field.Value));
        }

        return joined.ToString();
    }
}
