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
    public static string Of(MillerValue value) => MillerValueString.Of(value);

    /// <summary>Joins values' texts with a separator.</summary>
    /// <param name="values">The values.</param>
    /// <param name="separator">What goes between two of them.</param>
    /// <returns>The joined texts.</returns>
    /// <exception cref="MillerTextTooLongException">The joined text is longer than a .NET string can be; no value's text is made then.</exception>
    public static string Joined(IReadOnlyList<MillerValue> values, string separator)
    {
        MillerJoinedText.ThrowIfTooLong(MillerJoinedText.LengthOf(values.Select(MillerValueString.LengthOf), separator.Length));
        return string.Join(separator, values.Select(Of));
    }

    /// <summary>Joins the record's field names with commas, leaving one field out.</summary>
    /// <param name="record">The record.</param>
    /// <param name="except">The field to leave out, or <see langword="null"/>.</param>
    /// <returns>The joined names.</returns>
    public static string NamesJoined(MillerMap record, string? except) =>
        string.Join(',', record.Names.Where(name => name != except));

    /// <summary>Joins the texts to group the record's values by with commas, leaving one field out.</summary>
    /// <param name="record">The record.</param>
    /// <param name="except">The field to leave out, or <see langword="null"/>.</param>
    /// <returns>The joined values.</returns>
    public static string ValuesJoined(MillerMap record, string? except)
    {
        StringBuilder joined = new();
        foreach (KeyValuePair<string, MillerValue> field in record.Where(field => field.Key != except))
        {
            joined.Append(joined.Length == 0 ? string.Empty : ",").Append(MillerValueString.KeyOf(field.Value));
        }

        return joined.ToString();
    }
}
