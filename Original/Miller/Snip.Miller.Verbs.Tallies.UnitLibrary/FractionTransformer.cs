namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Holds every record while it sums the named fields by group; at the end emits the records in their order, each with
/// its values' shares of the sums. A record without the group-by fields passes unchanged. Like mlr, every record goes on
/// with the context of the end of the stream.
/// </summary>
/// <param name="fieldNames">The fields to take shares of.</param>
/// <param name="groupByFieldNames">The group-by field names.</param>
/// <param name="outputSuffix">What an output field's name adds to its input field's, such as <c>_fraction</c>.</param>
/// <param name="isCumulative">Whether each share includes the values before it in its group.</param>
/// <param name="arithmetic">The operators.</param>
/// <param name="reader">Reads grouping keys and refuses values that are not numbers.</param>
internal sealed class FractionTransformer(
    IReadOnlyList<string> fieldNames,
    IReadOnlyList<string> groupByFieldNames,
    string outputSuffix,
    bool isCumulative,
    FractionArithmetic arithmetic,
    TallyValueReader reader) : IRecordTransformer
{
    private readonly List<(MillerMap Record, GroupSums? Group)> held = [];
    private readonly Dictionary<string, GroupSums> groups = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = reader.GroupingKeyOf(record, groupByFieldNames);
        if (key is null)
        {
            this.held.Add((record, null));
            return;
        }

        bool isNewGroup = !this.groups.TryGetValue(key, out GroupSums? group);
        group ??= new GroupSums();
        this.groups[key] = group;
        this.held.Add((record, group));
        foreach (string fieldName in fieldNames)
        {
            MillerValue value = record.Get(fieldName);
            if (value.Kind is not (MillerValueKind.Absent or MillerValueKind.Empty))
            {
                this.AddToSum(group, isNewGroup, fieldName, value);
            }
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach ((MillerMap record, GroupSums? group) in this.held)
        {
            if (group is not null)
            {
                this.PutShares(record, group);
            }

            sink.Emit(record);
        }
    }

    /// <summary>
    /// Adds a value to its field's sum. mlr makes the map of running sums only while it handles a group's first record,
    /// so a field whose first number comes in a later record of the group makes it panic.
    /// </summary>
    private void AddToSum(GroupSums group, bool isNewGroup, string fieldName, MillerValue value)
    {
        _ = reader.NumberOf(value);
        if (group.Totals.TryGetValue(fieldName, out MillerValue? sum))
        {
            group.Totals[fieldName] = arithmetic.Add(sum, value);
            return;
        }

        if (!isNewGroup)
        {
            throw VerbStoppedException.Panic("assignment to entry in nil map");
        }

        group.Totals.Add(fieldName, value);
        group.Running.Add(fieldName, FractionArithmetic.Zero);
    }

    private void PutShares(MillerMap record, GroupSums group)
    {
        foreach (string fieldName in fieldNames)
        {
            MillerValue value = record.Get(fieldName);
            if (value.Kind != MillerValueKind.Absent)
            {
                record.Put(fieldName + outputSuffix, value.Kind == MillerValueKind.Empty ? value : this.ShareOf(group, fieldName, value));
            }
        }
    }

    private MillerValue ShareOf(GroupSums group, string fieldName, MillerValue value)
    {
        _ = reader.NumberOf(value);
        MillerValue numerator = value;
        if (isCumulative)
        {
            numerator = arithmetic.Add(value, SumOf(group.Running, fieldName));
            group.Running[fieldName] = numerator;
        }

        if (arithmetic.IsZero(numerator))
        {
            return FractionArithmetic.Zero;
        }

        MillerValue denominator = SumOf(group.Totals, fieldName);
        return arithmetic.IsZero(denominator) ? MillerValue.Error : arithmetic.Share(numerator, denominator);
    }

    /// <summary>Gets a field's sum; a field this verb itself added after the summing (<c>-f x,x_fraction</c>) has none, and mlr panics.</summary>
    private static MillerValue SumOf(Dictionary<string, MillerValue> sums, string fieldName) =>
        sums.TryGetValue(fieldName, out MillerValue? sum) ? sum : throw VerbStoppedException.NilPointerPanic();

    private sealed class GroupSums
    {
        public Dictionary<string, MillerValue> Totals { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, MillerValue> Running { get; } = new(StringComparer.Ordinal);
    }
}
