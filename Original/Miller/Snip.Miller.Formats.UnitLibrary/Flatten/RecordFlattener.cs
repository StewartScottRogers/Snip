using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Flattens a record's nested maps and arrays into scalar fields as mlr 6.24.0's auto-flatten does
/// for non-JSON output: <c>{"b":{"x":2}}</c> becomes <c>b.x=2</c>, array elements are numbered from 1,
/// and an empty map or array becomes the string <c>{}</c> or <c>[]</c>.
/// </summary>
public static class RecordFlattener
{
    /// <summary>Flattens a record.</summary>
    /// <param name="record">The record; it is not changed.</param>
    /// <param name="separator">The text joining a field's name to its nested keys (mlr's <c>--flatsep</c>, <c>.</c> by default).</param>
    /// <returns>
    /// <paramref name="record"/> itself when no value is a map or an array; otherwise a new record whose
    /// flattened fields sit where their field was, a later field with the same name replacing an earlier one in its place.
    /// </returns>
    public static MillerMap Flatten(MillerMap record, string separator)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(separator);
        if (!record.Any(field => field.Value.Kind is MillerValueKind.Map or MillerValueKind.Array))
        {
            return record;
        }

        MillerMap flattened = new();
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            PutFlattened(flattened, field.Key, field.Value, separator);
        }

        return flattened;
    }

    private static void PutFlattened(MillerMap flattened, string name, MillerValue value, string separator)
    {
        switch (value.Kind)
        {
            case MillerValueKind.Map:
                PutFlattenedMap(flattened, name, value.MapValue, separator);
                break;
            case MillerValueKind.Array:
                PutFlattenedArray(flattened, name, value.ArrayValue, separator);
                break;
            default:
                flattened.Put(name, value);
                break;
        }
    }

    private static void PutFlattenedMap(MillerMap flattened, string name, MillerMap map, string separator)
    {
        if (map.Count == 0)
        {
            flattened.Put(name, MillerValue.FromString("{}"));
            return;
        }

        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            PutFlattened(flattened, name + separator + entry.Key, entry.Value, separator);
        }
    }

    private static void PutFlattenedArray(MillerMap flattened, string name, IReadOnlyList<MillerValue> elements, string separator)
    {
        if (elements.Count == 0)
        {
            flattened.Put(name, MillerValue.FromString("[]"));
            return;
        }

        for (int index = 0; index < elements.Count; index++)
        {
            string position = (index + 1).ToString(CultureInfo.InvariantCulture);
            PutFlattened(flattened, name + separator + position, elements[index], separator);
        }
    }
}
