namespace Snip.Miller.Verbs.Fields;

/// <summary>Gives each record's fields the order of the first record that had the same names.</summary>
internal sealed class RegularizeTransformer : IRecordTransformer
{
    // By the sorted names joined with commas, as Miller does; so the names a,b and the one name "a,b" are the same to it.
    private readonly Dictionary<string, string[]> firstOrders = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    /// <exception cref="VerbStoppedException">A comma in a name made two different sets of names look the same, and mlr panics.</exception>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        string key = string.Join(',', record.Names.Order(StringComparer.Ordinal));
        if (this.firstOrders.TryAdd(key, [.. record.Names]))
        {
            sink.Emit(record);
            return;
        }

        MillerMap ordered = new();
        foreach (string name in this.firstOrders[key])
        {
            ordered.Put(name, record.Contains(name) ? record.Get(name) : throw Panic());
        }

        sink.Emit(ordered);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private static VerbStoppedException Panic() => new("panic: runtime error: invalid memory address or nil pointer dereference\n") { ExitCode = 2 };
}
