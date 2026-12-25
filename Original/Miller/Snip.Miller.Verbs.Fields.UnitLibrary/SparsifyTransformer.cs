namespace Snip.Miller.Verbs.Fields;

/// <summary>Drops the fields whose value is the filler.</summary>
/// <param name="filler">The text of the values to drop.</param>
/// <param name="names">The fields to look at, or <see langword="null"/> for all of them.</param>
internal sealed class SparsifyTransformer(string filler, IReadOnlySet<string>? names) : IRecordTransformer
{
    private readonly long fillerLength = filler.EnumerateRunes().Count();

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap kept = new();
        foreach ((string name, MillerValue value) in record)
        {
            bool isLookedAt = names is null || names.Contains(name);
            if (!isLookedAt || !this.IsFiller(value))
            {
                kept.Put(name, value);
            }
        }

        sink.Emit(kept);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    /// <summary>
    /// Tells whether a value's text is the filler. The text of a map or an array grows with the square of its depth, so it
    /// is made only when it is as long as the filler (ADR-0265).
    /// </summary>
    private bool IsFiller(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array
        ? MillerValueString.CodePointLengthOf(value) == this.fillerLength && MillerValueString.Of(value) == filler
        : MillerValueString.Of(value) == filler;
}
