using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>agate's <c>MaxLength</c> (<c>agate/aggregations/max_length.py</c>): the length of a text column's longest value.</summary>
/// <param name="columnIndex">The column.</param>
public sealed class AgateMaxLength(int columnIndex) : AgateAggregation(columnIndex)
{
    /// <summary>Ports <c>validate</c>: only <c>Text</c> columns.</summary>
    /// <param name="table">The table.</param>
    public override void Validate(AgateTable table) =>
        RequireType(table, "MaxLength can only be applied to columns containing Text data.", typeof(AgateText));

    /// <summary>Ports <c>run</c>: <c>Decimal(max(len(d) ...))</c> in code points, <c>Decimal('0')</c> when there is no value.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A <see cref="PythonDecimal"/>.</returns>
    public override object? Run(AgateTable table)
    {
        IReadOnlyList<object> data = AgateColumnValues.WithoutNulls(table, ColumnIndex);
        int longest = data.Count == 0 ? 0 : data.Max(value => PythonCodePointText.Length((string)value));
        return PythonDecimalArithmetic.FromInteger(longest);
    }
}
