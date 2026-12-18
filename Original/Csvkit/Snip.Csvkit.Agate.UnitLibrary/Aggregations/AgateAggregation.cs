using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// agate 1.14.2's <c>Aggregation</c> (<c>agate/aggregations/base.py</c>) over one column, applied as
/// <c>Table.aggregate</c> applies a single aggregation (<c>agate/table/aggregate.py</c>): <c>validate</c>, then
/// <c>run</c>. A result is a Python value: <see cref="PythonDecimal"/>, <see cref="int"/>, <see cref="bool"/>, a date,
/// datetime or timedelta, or <see langword="null"/> for <c>None</c>. agate's <c>NullCalculationWarning</c>, which
/// csvstat silences (csvstat.py line 231), is not raised.
/// </summary>
/// <param name="columnIndex">The column's index (<c>table.columns[column_name]</c>).</param>
public abstract class AgateAggregation(int columnIndex)
{
    /// <summary>Gets the column's index.</summary>
    public int ColumnIndex { get; } = columnIndex;

    /// <summary>Ports <c>Table.aggregate(aggregation)</c>: <see cref="Validate"/>, then <see cref="Run"/>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The aggregate.</returns>
    /// <exception cref="PythonException"><c>agate.exceptions.DataTypeError</c>, or what the calculation raises.</exception>
    public object? Aggregate(AgateTable table)
    {
        Validate(table);
        return Run(table);
    }

    /// <summary>Ports <c>validate</c>: by default accepts every column.</summary>
    /// <param name="table">The table.</param>
    /// <exception cref="PythonException"><c>agate.exceptions.DataTypeError</c> for a column of the wrong type.</exception>
    public virtual void Validate(AgateTable table)
    {
    }

    /// <summary>Ports <c>run</c>.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The aggregate.</returns>
    public abstract object? Run(AgateTable table);

    /// <summary>Raises <c>DataTypeError(message)</c> unless the column's type is one of <paramref name="allowed"/>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="message">The error's text.</param>
    /// <param name="allowed">The data types the aggregation accepts.</param>
    /// <exception cref="PythonException"><c>agate.exceptions.DataTypeError</c>.</exception>
    protected void RequireType(AgateTable table, string message, params Type[] allowed)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(allowed);
        AgateDataType dataType = table.ColumnTypes[ColumnIndex];
        if (!allowed.Any(type => type.IsInstanceOfType(dataType)))
        {
            throw new PythonException("agate.exceptions.DataTypeError", message);
        }
    }
}
