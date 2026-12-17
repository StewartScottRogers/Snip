using System.Globalization;
using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Unflattens a record's separated field names into nested maps and arrays as mlr 6.24.0's
/// auto-unflatten does for JSON output from non-JSON input: <c>b.x=2</c> becomes <c>{"b":{"x":2}}</c>,
/// a map whose keys run 1, 2, 3 … becomes an array, and the strings <c>{}</c> and <c>[]</c> become an
/// empty map and an empty array. One instance serves one run: it warns about each field name once.
/// </summary>
public sealed class RecordUnflattener
{
    private readonly string separator;
    private readonly TextWriter warnings;
    private readonly HashSet<string> warnedNames = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="RecordUnflattener"/> class.</summary>
    /// <param name="separator">The text splitting a field's name into nested keys (mlr's <c>--flatsep</c>, <c>.</c> by default).</param>
    /// <param name="warnings">
    /// Where the warning goes, once per field name, when a name holds the separator but splits into
    /// an empty key (<c>.j</c>, <c>k.</c>, <c>l..m</c>); mlr writes it to standard error and keeps the name as it is.
    /// </param>
    public RecordUnflattener(string separator, TextWriter warnings)
    {
        ArgumentNullException.ThrowIfNull(separator);
        ArgumentNullException.ThrowIfNull(warnings);
        this.separator = separator;
        this.warnings = warnings;
    }

    /// <summary>Unflattens a record.</summary>
    /// <param name="record">The record; it is not changed.</param>
    /// <returns>
    /// A new record. A field is put along its key path, replacing any scalar in the way with a map;
    /// a path through an array is dropped, as mlr drops it.
    /// </returns>
    public MillerMap Unflatten(MillerMap record)
    {
        ArgumentNullException.ThrowIfNull(record);
        MillerMap unflattened = new();
        HashSet<string> nestedNames = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            MillerValue value = UnflattenTerminal(field.Value);
            string[]? path = this.SplitName(field.Key);
            if (path is null)
            {
                unflattened.Put(field.Key, value);
                continue;
            }

            nestedNames.Add(path[0]);
            PutAlongPath(unflattened, path, value);
        }

        foreach (string name in nestedNames)
        {
            unflattened.Put(name, Arrayify(unflattened.Get(name)));
        }

        return unflattened;
    }

    private static MillerValue UnflattenTerminal(MillerValue value)
    {
        if (value.Kind != MillerValueKind.String)
        {
            return value.DeepCopy();
        }

        return value.OutputText switch
        {
            "{}" => MillerValue.FromMap(new MillerMap()),
            "[]" => MillerValue.FromArray([]),
            _ => value,
        };
    }

    private static void PutAlongPath(MillerMap record, string[] path, MillerValue value)
    {
        MillerMap level = record;
        foreach (string key in path[..^1])
        {
            MillerValue child = level.Get(key);
            if (child.Kind == MillerValueKind.Array)
            {
                return;
            }

            if (child.Kind != MillerValueKind.Map)
            {
                child = MillerValue.FromMap(new MillerMap());
                level.Put(key, child);
            }

            level = child.MapValue;
        }

        level.Put(path[^1], value);
    }

    private static MillerValue Arrayify(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Map => ArrayifyMap(value),
        MillerValueKind.Array => MillerValue.FromArray([.. value.ArrayValue.Select(Arrayify)]),
        _ => value,
    };

    private static MillerValue ArrayifyMap(MillerValue value)
    {
        MillerMap map = value.MapValue;
        bool numberedFromOne = map.Count > 0;
        int position = 0;
        foreach (string name in map.Names.ToArray())
        {
            position++;
            numberedFromOne &= name == position.ToString(CultureInfo.InvariantCulture);
            map.Put(name, Arrayify(map.Get(name)));
        }

        return numberedFromOne ? MillerValue.FromArray([.. map.Select(field => field.Value)]) : value;
    }

    private string[]? SplitName(string name)
    {
        // An empty name splits into no keys at all (mlr stops with an internal coding error there); it stays as it is.
        if (name.Length == 0 || !name.Contains(this.separator, StringComparison.Ordinal))
        {
            return null;
        }

        string[] path = this.SplitOnSeparator(name);
        if (Array.TrueForAll(path, key => key.Length > 0))
        {
            return path;
        }

        this.WarnOnce(name);
        return null;
    }

    private string[] SplitOnSeparator(string name) => this.separator.Length == 0
        ? [.. name.EnumerateRunes().Select(rune => rune.ToString())]
        : name.Split(this.separator);

    private void WarnOnce(string name)
    {
        if (this.warnedNames.Add(name))
        {
            this.warnings.Write(
                $"mlr: field name \"{name}\" contains separator \"{this.separator}\" but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.\n");
        }
    }
}
