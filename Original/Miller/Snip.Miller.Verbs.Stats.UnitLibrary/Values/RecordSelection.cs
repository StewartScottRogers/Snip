using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Picks named fields' values out of a record as Miller's <c>GetSelectedValuesJoined</c> does: all
/// of them or none, with a grouping key of their texts joined by commas.
/// </summary>
internal static class RecordSelection
{
    /// <summary>Gets the named fields' values and their grouping key.</summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldNames">The field names.</param>
    /// <param name="groupingKey">The values' texts joined by commas; empty for no names.</param>
    /// <param name="values">The values, in the order of <paramref name="fieldNames"/>.</param>
    /// <returns><see langword="false"/> when the record lacks any of the fields.</returns>
    public static bool TrySelect(MillerMap record, IReadOnlyList<string> fieldNames, out string groupingKey, out MillerValue[] values)
    {
        groupingKey = string.Empty;
        values = new MillerValue[fieldNames.Count];
        StringBuilder key = new();
        for (int index = 0; index < fieldNames.Count; index++)
        {
            if (!record.Contains(fieldNames[index]))
            {
                return false;
            }

            values[index] = record.Get(fieldNames[index]);
            key.Append(index > 0 ? "," : string.Empty).Append(MillerValueString.KeyOf(values[index]));
        }

        groupingKey = key.ToString();
        return true;
    }
}
