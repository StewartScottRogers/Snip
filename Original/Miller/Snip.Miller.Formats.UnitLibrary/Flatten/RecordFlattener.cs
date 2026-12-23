using System.Text;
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
    /// <param name="fieldNames">The fields to flatten, as mlr's <c>flatten -f</c> names them, or <see langword="null"/> for every field.</param>
    /// <returns>
    /// <paramref name="record"/> itself when no value is a map or an array; otherwise a new record whose
    /// flattened fields sit where their field was, a later field with the same name replacing an earlier one in its place.
    /// </returns>
    public static MillerMap Flatten(MillerMap record, string separator, IReadOnlySet<string>? fieldNames = null)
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
            if (fieldNames is null || fieldNames.Contains(field.Key))
            {
                PutFlattened(flattened, field.Key, field.Value, separator);
                continue;
            }

            flattened.Put(field.Key, field.Value);
        }

        return flattened;
    }

    /// <summary>Puts one field's flattened fields, however deeply its value nests: the collections part-way through are on the heap, not the call stack.</summary>
    private static void PutFlattened(MillerMap flattened, string fieldName, MillerValue fieldValue, string separator)
    {
        StringBuilder name = new(fieldName);
        Stack<FlatteningCollection> open = new();
        PutTerminalOrOpen(flattened, name, fieldValue, open);
        while (open.TryPeek(out FlatteningCollection? innermost))
        {
            name.Length = innermost.NameLength;
            if (innermost.TakeNext() is not (string key, MillerValue value))
            {
                open.Pop();
                continue;
            }

            name.Append(separator).Append(key);
            PutTerminalOrOpen(flattened, name, value, open);
        }
    }

    private static void PutTerminalOrOpen(MillerMap flattened, StringBuilder name, MillerValue value, Stack<FlatteningCollection> open)
    {
        MillerValue? terminal = value.Kind switch
        {
            MillerValueKind.Map => value.MapValue.Count == 0 ? MillerValue.FromString("{}") : null,
            MillerValueKind.Array => value.ArrayValue.Count == 0 ? MillerValue.FromString("[]") : null,
            _ => value,
        };
        if (terminal is null)
        {
            open.Push(new FlatteningCollection(value, name.Length));
            return;
        }

        flattened.Put(name.ToString(), terminal);
    }
}
