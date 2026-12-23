namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>The values <c>bootstrap-ci</c> holds of one group until the end of the stream.</summary>
/// <param name="groupByValues">The group-by fields and their values, which start the group's output record.</param>
internal sealed class ValueGroup(MillerMap groupByValues)
{
    private readonly Dictionary<string, List<MillerValue>> valuesByFieldName = new(StringComparer.Ordinal);
    private readonly List<(string FieldName, List<MillerValue> Values)> fields = [];

    /// <summary>Gets the group-by fields and their values.</summary>
    public MillerMap GroupByValues { get; } = groupByValues;

    /// <summary>Gets the value fields seen in the group with their values, in the order first seen; each has at least one.</summary>
    public IReadOnlyList<(string FieldName, List<MillerValue> Values)> Fields => this.fields;

    /// <summary>Holds one value.</summary>
    /// <param name="fieldName">The value field's name.</param>
    /// <param name="value">The value.</param>
    public void Add(string fieldName, MillerValue value)
    {
        if (!this.valuesByFieldName.TryGetValue(fieldName, out List<MillerValue>? values))
        {
            values = [];
            this.valuesByFieldName.Add(fieldName, values);
            this.fields.Add((fieldName, values));
        }

        values.Add(value);
    }
}
