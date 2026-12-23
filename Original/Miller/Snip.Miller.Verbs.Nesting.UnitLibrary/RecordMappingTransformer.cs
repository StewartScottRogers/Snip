namespace Snip.Miller.Verbs.Nesting;

/// <summary>Emits, for each record, the one record a function makes of it.</summary>
/// <param name="map">Makes the record to emit; it may change and return the one it is given.</param>
internal sealed class RecordMappingTransformer(Func<MillerMap, MillerMap> map) : IRecordTransformer
{
    /// <summary>Makes a transformer that replaces the values of the named fields in their places.</summary>
    /// <param name="fieldNames">The fields, or <see langword="null"/> for every field.</param>
    /// <param name="replace">Gives a field's new value.</param>
    /// <returns>The transformer.</returns>
    public static RecordMappingTransformer OfValues(IReadOnlySet<string>? fieldNames, Func<MillerValue, MillerValue> replace) => new(record =>
    {
        foreach (string name in record.Names.Where(name => fieldNames is null || fieldNames.Contains(name)))
        {
            record.Put(name, replace(record.Get(name)));
        }

        return record;
    });

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        sink.Emit(map(record));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
