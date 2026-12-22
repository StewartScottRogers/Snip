using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Python's <c>repr()</c> of the values an INSERT is given, for the parameters SQLAlchemy's errors show.</summary>
internal static class AgateSqlValueRepr
{
    private static readonly Dictionary<Type, Func<object, string>> ReprsByType = new()
    {
        [typeof(bool)] = value => (bool)value ? "True" : "False",
        [typeof(PythonDecimal)] = value => $"Decimal('{value}')",
        [typeof(PythonDate)] = value => OfDate(((PythonDate)value).Value),
        [typeof(PythonDateTime)] = value => OfDateTime((PythonDateTime)value),
        [typeof(PythonTimeDelta)] = value => OfTimeDelta((PythonTimeDelta)value),
        [typeof(string)] = value => PythonStringRepr.Repr((string)value),
    };

    /// <summary>A value as <c>sqlite3</c> is given it: SQLAlchemy's bind processor's result (<see cref="AgateSqlValueBinder"/>).</summary>
    /// <param name="value">The value as agate holds it.</param>
    /// <returns>The <c>repr()</c> of the bound value.</returns>
    internal static string OfBound(object? value)
    {
        SqlValue bound = AgateSqlValueBinder.Bind(value);
        return bound.StorageClass switch
        {
            // SQLite stores a NaN as NULL, but Python still holds the float.
            SqlStorageClass.Null => value is null ? "None" : "nan",
            SqlStorageClass.Integer => bound.Integer.ToString(CultureInfo.InvariantCulture),
            SqlStorageClass.Real => PythonFloat.Repr(bound.Real),
            _ => PythonStringRepr.Repr(bound.Text),
        };
    }

    /// <summary>A row before conversion: the <c>dict(zip(self.column_names, row))</c> of agate-sql 0.7.3 (<c>agatesql/table.py</c> line 295).</summary>
    /// <param name="columnNames">The column names.</param>
    /// <param name="row">The row's values, as agate holds them.</param>
    /// <returns>The <c>repr()</c> of the dict.</returns>
    internal static string OfRow(IEnumerable<string> columnNames, IEnumerable<object?> row) =>
        "{" + string.Join(", ", columnNames.Zip(row, (name, value) => $"{PythonStringRepr.Repr(name)}: {Of(value)}")) + "}";

    /// <summary>A value as agate holds it.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its <c>repr()</c>.</returns>
    internal static string Of(object? value) => value is null ? "None" : ReprsByType[value.GetType()](value);

    /// <summary>CPython 3.14.0 <c>date_repr</c> (<c>Modules/_datetimemodule.c</c>).</summary>
    private static string OfDate(DateOnly date) =>
        string.Create(CultureInfo.InvariantCulture, $"datetime.date({date.Year}, {date.Month}, {date.Day})");

    /// <summary>
    /// CPython 3.14.0 <c>datetime_repr</c>: seconds only when they or the microseconds are not zero, microseconds only when
    /// they are not, and an aware one's <c>tzinfo</c>.
    /// </summary>
    private static string OfDateTime(PythonDateTime datetime)
    {
        DateTime value = datetime.Value;
        int microseconds = (value.Millisecond * 1000) + value.Microsecond;
        List<int> fields = [value.Year, value.Month, value.Day, value.Hour, value.Minute];
        if (value.Second != 0 || microseconds != 0)
        {
            fields.Add(value.Second);
        }

        if (microseconds != 0)
        {
            fields.Add(microseconds);
        }

        string zone = datetime.UtcOffset is TimeSpan offset ? ", tzinfo=" + OfTimeZone(offset) : string.Empty;
        return $"datetime.datetime({string.Join(", ", fields.Select(field => field.ToString(CultureInfo.InvariantCulture)))}{zone})";
    }

    /// <summary>CPython 3.14.0 <c>timezone_repr</c>.</summary>
    private static string OfTimeZone(TimeSpan offset) =>
        offset == TimeSpan.Zero
            ? "datetime.timezone.utc"
            : $"datetime.timezone({OfTimeDelta(new PythonTimeDelta(0, 0, offset.Ticks / TimeSpan.TicksPerMicrosecond))})";

    /// <summary>CPython 3.14.0 <c>delta_repr</c>: the fields that are not zero, or <c>0</c>.</summary>
    private static string OfTimeDelta(PythonTimeDelta interval)
    {
        (string Name, long Value)[] fields = [("days", interval.Days), ("seconds", interval.Seconds), ("microseconds", interval.Microseconds)];
        string[] shown = [.. fields.Where(field => field.Value != 0).Select(field => string.Create(CultureInfo.InvariantCulture, $"{field.Name}={field.Value}"))];
        return $"datetime.timedelta({(shown.Length == 0 ? "0" : string.Join(", ", shown))})";
    }
}
