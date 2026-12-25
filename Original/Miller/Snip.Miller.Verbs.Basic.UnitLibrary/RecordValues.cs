using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// The texts Miller's verbs group and compare records and values by (<c>MillerValueString.KeyOf</c>): the comma-joined
/// values of selected fields (<c>GetSelectedValuesJoined</c>), and a whole record, which is what <c>uniq -a</c> tells
/// records apart by.
/// </summary>
internal static class RecordValues
{
    /// <summary>Joins the selected fields' texts with commas; <see langword="false"/> when the record lacks one.</summary>
    public static bool TryJoinSelected(MillerMap record, IReadOnlyList<string> names, out string key) =>
        TrySelect(record, names, out key, out _);

    /// <summary>Joins the selected fields' texts with commas and copies their values; <see langword="false"/> when the record lacks one.</summary>
    public static bool TrySelect(MillerMap record, IReadOnlyList<string> names, out string key, out List<MillerValue> values)
    {
        values = new List<MillerValue>(names.Count);
        key = string.Empty;
        foreach (string name in names)
        {
            if (!record.Contains(name))
            {
                return false;
            }

            values.Add(record.Get(name).DeepCopy());
        }

        key = string.Join(',', values.Select(MillerValueString.KeyOf));
        return true;
    }

    /// <summary>Gets a record's text: two records with the same text are the same record to <c>uniq -a</c>. mlr has none for a record that holds an absent, so all of those are one.</summary>
    public static string RecordKey(MillerMap record)
    {
        MillerValue whole = MillerValue.FromMap(record);
        return MillerAbsentValues.IsIn(whole) ? string.Empty : MillerValueString.KeyOf(whole);
    }
}
