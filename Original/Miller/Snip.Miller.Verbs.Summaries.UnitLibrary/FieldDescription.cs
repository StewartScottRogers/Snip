using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>What <c>describe</c> gathers about one field.</summary>
internal sealed class FieldDescription
{
    private readonly OrderedDictionary<string, long> countsByType = new(StringComparer.Ordinal);
    private readonly OrderedDictionary<string, MillerValue> firstValuesByKey = new(StringComparer.Ordinal);
    private readonly Stats1Statistic count = StatisticMaker.Make("count");
    private readonly Stats1Statistic nullCount = StatisticMaker.Make("null_count");
    private readonly Stats1Statistic minimum = StatisticMaker.Make("min");
    private readonly Stats1Statistic maximum = StatisticMaker.Make("max");

    /// <summary>Takes one value of the field.</summary>
    /// <param name="value">The value; an empty one counts too.</param>
    public void Ingest(MillerValue value)
    {
        this.countsByType[value.TypeName] = this.countsByType.GetValueOrDefault(value.TypeName) + 1;
        this.firstValuesByKey.TryAdd(MillerValueString.KeyOf(value), value);
        this.count.Ingest(value);
        this.nullCount.Ingest(value);
        this.minimum.Ingest(value);
        this.maximum.Ingest(value);
    }

    /// <summary>Gives the record that describes the field.</summary>
    /// <param name="name">The field's name.</param>
    /// <param name="maximumValues">How many distinct values the field may have for them to be listed; 0 lists none.</param>
    /// <returns>A new record.</returns>
    public MillerMap ToRecord(string name, long maximumValues)
    {
        MillerMap types = new();
        foreach ((string typeName, long typeCount) in this.countsByType)
        {
            types.Put(typeName, MillerValue.FromInt(typeCount));
        }

        MillerMap record = new();
        record.Put("field_name", MillerValue.FromString(name));
        record.Put("types", MillerValue.FromMap(types));
        record.Put("count", this.count.Emit());
        record.Put("null_count", this.nullCount.Emit());
        record.Put("distinct_count", MillerValue.FromInt(this.firstValuesByKey.Count));
        record.Put("min", this.minimum.Emit());
        record.Put("max", this.maximum.Emit());

        // A described field has at least one value, so a maximum of 0 lists none.
        if (this.firstValuesByKey.Count <= maximumValues)
        {
            record.Put("values", MillerValue.FromArray([.. this.firstValuesByKey.Values]));
        }

        return record;
    }
}
