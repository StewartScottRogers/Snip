namespace Snip.Miller.Verbs.Summaries;

/// <summary>
/// Drops every record of the input and, at its end, emits the summary of its fields: a record for each field, or with
/// <c>--transpose</c> a record for each summarizer.
/// </summary>
/// <param name="summarizers">The chosen summarizers, in the order they are shown.</param>
/// <param name="newFieldSummary">Makes the summary of a field not seen before.</param>
/// <param name="transpose">Whether each field is a column (<c>--transpose</c>) rather than a record.</param>
internal sealed class SummaryTransformer(IReadOnlyList<string> summarizers, Func<FieldSummary> newFieldSummary, bool transpose) : IRecordTransformer
{
    private const string FieldNameColumn = "field_name";

    private readonly OrderedDictionary<string, FieldSummary> fields = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        foreach ((string name, MillerValue value) in record)
        {
            if (!this.fields.TryGetValue(name, out FieldSummary? field))
            {
                field = newFieldSummary();
                this.fields.Add(name, field);
            }

            field.Ingest(value);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach (MillerMap record in transpose ? this.RecordPerSummarizer(sink.Cancellation) : this.RecordPerField(sink.Cancellation))
        {
            sink.Emit(record);
        }
    }

    private IEnumerable<MillerMap> RecordPerField(CancellationToken cancellation)
    {
        foreach ((string name, FieldSummary field) in this.fields)
        {
            MillerMap record = new();
            record.Put(FieldNameColumn, MillerValue.FromString(name));
            foreach (string summarizer in summarizers)
            {
                record.Put(summarizer, field.Emit(summarizer, cancellation));
            }

            yield return record;
        }
    }

    private IEnumerable<MillerMap> RecordPerSummarizer(CancellationToken cancellation)
    {
        foreach (string summarizer in summarizers)
        {
            MillerMap record = new();
            record.Put(FieldNameColumn, MillerValue.FromString(summarizer));
            foreach ((string name, FieldSummary field) in this.fields)
            {
                record.Put(name, field.Emit(summarizer, cancellation));
            }

            yield return record;
        }
    }
}
