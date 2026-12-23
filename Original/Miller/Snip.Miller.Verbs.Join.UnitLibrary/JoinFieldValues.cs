using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>How join reads a record's join fields: whether it can pair, its grouping key, and Miller's lexical order.</summary>
internal static class JoinFieldValues
{
    /// <summary>
    /// Reads a record's join-field values. A record can pair only when it has every join field
    /// and, with <c>--ignore-empty</c>, none of them is empty.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="joinFieldNames">The join-field names, in order.</param>
    /// <param name="ignoreEmptyJoinFields">Whether an empty join field makes the record unpairable.</param>
    /// <param name="values">The values, in the order of <paramref name="joinFieldNames"/>, when the record can pair.</param>
    /// <returns><see langword="true"/> when the record can pair.</returns>
    internal static bool TryReadPairable(MillerMap record, IReadOnlyList<string> joinFieldNames, bool ignoreEmptyJoinFields, out IReadOnlyList<MillerValue> values)
    {
        values = Read(record, joinFieldNames);
        if (values.Any(value => value.Kind == MillerValueKind.Absent))
        {
            return false;
        }

        return !ignoreEmptyJoinFields || values.All(value => value.Kind != MillerValueKind.Empty);
    }

    /// <summary>Reads a record's join-field values, absent where the record lacks the field.</summary>
    /// <param name="record">The record.</param>
    /// <param name="joinFieldNames">The join-field names, in order.</param>
    /// <returns>The values, in order.</returns>
    internal static IReadOnlyList<MillerValue> Read(MillerMap record, IReadOnlyList<string> joinFieldNames) =>
        [.. joinFieldNames.Select(record.Get)];

    /// <summary>Gives the key the unsorted join groups by: the values' texts joined by commas, as mlr 6.24.0 does (so <c>x=1,2;y=3</c> meets <c>x=1;y=2,3</c>).</summary>
    /// <param name="values">The join-field values.</param>
    /// <returns>The grouping key.</returns>
    internal static string GroupingKey(IReadOnlyList<MillerValue> values) => string.Join(",", values.Select(MillerValueString.KeyOf));

    /// <summary>Compares two lists of join-field values by their texts' UTF-8 bytes, field by field, as the sorted join (<c>-s</c>) does.</summary>
    /// <param name="left">The left values.</param>
    /// <param name="right">The right values, as many as the left.</param>
    /// <returns>Negative, zero or positive as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    internal static int CompareLexically(IReadOnlyList<MillerValue> left, IReadOnlyList<MillerValue> right)
    {
        for (int i = 0; i < left.Count; i++)
        {
            int comparison = Encoding.UTF8.GetBytes(MillerValueString.KeyOf(left[i])).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(MillerValueString.KeyOf(right[i])));
            if (comparison != 0)
            {
                return Math.Sign(comparison);
            }
        }

        return 0;
    }
}
