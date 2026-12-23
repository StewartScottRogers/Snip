using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>
/// Unflattens a record's separated field names into nested maps and arrays as mlr 6.24.0's
/// auto-unflatten does for JSON output from non-JSON input: <c>b.x=2</c> becomes <c>{"b":{"x":2}}</c>,
/// a map whose keys run 1, 2, 3 … becomes an array, and the strings <c>{}</c> and <c>[]</c> become an
/// empty map and an empty array. It warns about each field name once.
/// </summary>
public sealed class RecordUnflattener
{
    private readonly string separator;
    private readonly TextWriter warnings;
    private readonly ISet<string> warnedNames;

    /// <summary>Initializes a new instance of the <see cref="RecordUnflattener"/> class.</summary>
    /// <param name="separator">The text splitting a field's name into nested keys (mlr's <c>--flatsep</c>, <c>.</c> by default).</param>
    /// <param name="warnings">
    /// Where the warning goes, once per field name, when a name holds the separator but splits into
    /// an empty key (<c>.j</c>, <c>k.</c>, <c>l..m</c>); mlr writes it to standard error and keeps the name as it is.
    /// </param>
    /// <param name="warnedNames">The names already warned about, which it adds to, when a run has several unflatteners; <see langword="null"/> for its own.</param>
    public RecordUnflattener(string separator, TextWriter warnings, ISet<string>? warnedNames = null)
    {
        ArgumentNullException.ThrowIfNull(separator);
        ArgumentNullException.ThrowIfNull(warnings);
        this.separator = separator;
        this.warnings = warnings;
        this.warnedNames = warnedNames ?? new HashSet<string>(StringComparer.Ordinal);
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
        return Nest(record, this.SplitName);
    }

    /// <summary>
    /// Unflattens only the fields whose names start with one of the given keys, as mlr's <c>unflatten -f</c> does. Unlike
    /// <see cref="Unflatten"/> it follows a name that splits into an empty key as far as Miller can index with it: an
    /// empty key can only be a path's last, in a map that is already there; otherwise the value is lost.
    /// </summary>
    /// <param name="record">The record; it is not changed.</param>
    /// <param name="firstKeys">The keys, each the part of a field's name before the separator.</param>
    /// <returns>A new record.</returns>
    /// <exception cref="MillerFormatException">No field was left under one of the keys, or a name is empty and so is the separator: mlr stops with an internal coding error.</exception>
    public MillerMap UnflattenNamed(MillerMap record, IReadOnlySet<string> firstKeys)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(firstKeys);
        return Nest(record, name => this.SplitNameUnder(firstKeys, name));
    }

    private static MillerMap Nest(MillerMap record, Func<string, string[]?> splitName)
    {
        MillerMap unflattened = new();
        HashSet<string> nestedNames = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            MillerValue value = UnflattenTerminal(field.Value);
            string[]? path = splitName(field.Key);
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
            MillerValue nested = unflattened.Get(name);
            unflattened.Put(name, nested.Kind == MillerValueKind.Absent ? throw InternalCodingError(249) : MapArrayifier.Arrayify(nested));
        }

        return unflattened;
    }

    private static MillerFormatException InternalCodingError(int line) =>
        new($"Internal coding error detected at file mlrmap_flatten_unflatten.go line {line}");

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
        for (int index = 0; index < path.Length - 1; index++)
        {
            MillerMap? next = NextLevel(level, path[index], path[index + 1]);
            if (next is null)
            {
                return;
            }

            level = next;
        }

        level.Put(path[^1], value);
    }

    /// <summary>Gives the map under a key, made there when the key holds none.</summary>
    /// <returns>The map, or <see langword="null"/> where Miller drops the value: at an array, at an empty key, or when the map would be made for an empty key.</returns>
    private static MillerMap? NextLevel(MillerMap level, string key, string keyAfter)
    {
        MillerValue child = level.Get(key);
        if (key.Length == 0 || child.Kind == MillerValueKind.Array)
        {
            return null;
        }

        if (child.Kind == MillerValueKind.Map)
        {
            return child.MapValue;
        }

        if (keyAfter.Length == 0)
        {
            return null;
        }

        MillerMap made = new();
        level.Put(key, MillerValue.FromMap(made));
        return made;
    }

    private string[]? SplitNameUnder(IReadOnlySet<string> firstKeys, string name)
    {
        if (!name.Contains(this.separator, StringComparison.Ordinal))
        {
            return null;
        }

        string[] path = name.Length == 0 ? throw InternalCodingError(225) : this.SplitOnSeparator(name);
        return firstKeys.Contains(path[0]) ? path : null;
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
                $"mlr: field name {GoQuotedText.Quote(name)} contains separator {GoQuotedText.Quote(this.separator)} but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.\n");
        }
    }
}
