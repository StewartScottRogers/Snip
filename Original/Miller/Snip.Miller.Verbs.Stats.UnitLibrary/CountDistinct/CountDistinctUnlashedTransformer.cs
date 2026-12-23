using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>
/// mlr 6.24.0's <c>count-distinct -u</c>: each chosen field counted on its own. At end of stream,
/// one record <c>field=,value=,count=</c> per field and distinct value, fields in the order first
/// asked for (even by a record that lacked them), values in the order first seen.
/// </summary>
/// <param name="chooser">Chooses the fields to count.</param>
internal sealed class CountDistinctUnlashedTransformer(CountDistinctFieldChooser chooser) : IRecordTransformer
{
    private readonly Dictionary<string, FieldCounts> countsByField = new(StringComparer.Ordinal);
    private readonly List<string> fieldOrder = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in chooser.FieldNamesFor(record))
        {
            if (!this.countsByField.TryGetValue(fieldName, out FieldCounts? counts))
            {
                counts = new FieldCounts();
                this.countsByField.Add(fieldName, counts);
                this.fieldOrder.Add(fieldName);
            }

            if (record.Contains(fieldName))
            {
                counts.Count(record.Get(fieldName));
            }
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in this.fieldOrder)
        {
            foreach ((MillerValue value, long count) in this.countsByField[fieldName].InOrder())
            {
                MillerMap output = new();
                output.Put("field", MillerValue.FromString(fieldName));
                output.Put("value", value);
                output.Put("count", MillerValue.FromInt(count));
                sink.Emit(output);
            }
        }
    }

    private sealed class FieldCounts
    {
        private readonly Dictionary<string, int> indexByText = new(StringComparer.Ordinal);
        private readonly List<(MillerValue Value, long Count)> entries = [];

        public void Count(MillerValue value)
        {
            string text = MillerValueString.KeyOf(value);
            if (this.indexByText.TryGetValue(text, out int index))
            {
                this.entries[index] = (this.entries[index].Value, this.entries[index].Count + 1);
                return;
            }

            this.indexByText.Add(text, this.entries.Count);
            this.entries.Add((value, 1));
        }

        public IEnumerable<(MillerValue Value, long Count)> InOrder() => this.entries;
    }
}
