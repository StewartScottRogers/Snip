namespace Snip.Miller.Verbs.Summaries;

/// <summary>Drops every record of the input and, at its end, emits a record that describes each of its fields.</summary>
/// <param name="maximumValues">How many distinct values a field may have for them to be listed; 0 lists none.</param>
/// <param name="collectionText">Gives a map's or array's text, by which its distinct values are told apart.</param>
internal sealed class DescribeTransformer(long maximumValues, Func<MillerValue, string> collectionText) : IRecordTransformer
{
    private readonly OrderedDictionary<string, FieldDescription> fields = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        foreach ((string name, MillerValue value) in record)
        {
            if (!this.fields.TryGetValue(name, out FieldDescription? field))
            {
                field = new FieldDescription(collectionText);
                this.fields.Add(name, field);
            }

            field.Ingest(value);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach ((string name, FieldDescription field) in this.fields)
        {
            sink.Emit(field.ToRecord(name, maximumValues));
        }
    }
}
