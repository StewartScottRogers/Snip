namespace Snip.Miller.Verbs.Fields;

/// <summary>Puts the selected fields of each record first, sorted by name, and the others after them in the order they had.</summary>
/// <param name="sortNames">Sorts names in place.</param>
/// <param name="isSelected">Tells whether a field, by its name, is one to sort.</param>
internal sealed class SortSelectedFieldsTransformer(Action<string[]> sortNames, Func<string, bool> isSelected) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        ILookup<bool, string> names = record.Names.ToLookup(isSelected);
        string[] selected = [.. names[true]];
        sortNames(selected);
        MillerMap ordered = new();
        foreach (string name in selected.Concat(names[false]))
        {
            ordered.Put(name, record.Get(name));
        }

        sink.Emit(ordered);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
