using System.Globalization;
using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>
/// The value <c>sqlite3</c> is given for each agate value: SQLAlchemy 2.1.10's bind processors, on its <c>sqlite</c>
/// dialect, of the column types agate-sql gives agate's six types.
/// </summary>
internal static class AgateSqlValueBinder
{
    /// <summary>The epoch of SQLAlchemy's <c>Interval</c>, 1970-01-01 (<c>sql/sqltypes.py</c> line 2320).</summary>
    private static readonly DateOnly IntervalEpoch = new(1970, 1, 1);

    private static readonly Dictionary<Type, Func<object, SqlValue>> BindersByType = new()
    {
        [typeof(bool)] = value => SqlValue.FromInteger((bool)value ? 1 : 0),
        [typeof(PythonDecimal)] = value => SqlValue.FromReal(ToFloat((PythonDecimal)value)),
        [typeof(PythonDate)] = value => SqlValue.FromText(((PythonDate)value).IsoFormat()),
        [typeof(PythonDateTime)] = value => SqlValue.FromText(StorageFormat(((PythonDateTime)value).Value)),
        [typeof(PythonTimeDelta)] = value => SqlValue.FromText(StorageFormat(EpochPlus((PythonTimeDelta)value))),
        [typeof(string)] = value => SqlValue.FromText((string)value),
    };

    /// <summary>
    /// Converts one cast value: None is NULL; a Boolean is 1 or 0 (<c>Boolean.bind_processor</c>, <c>sql/sqltypes.py</c>
    /// lines 2250-2266); a Number a float; a Date <c>YYYY-MM-DD</c> (<c>dialects/sqlite/base.py</c> line 1323); a
    /// DateTime and a TimeDelta text with six digits of microseconds; Text itself.
    /// </summary>
    /// <param name="value">The value as agate holds it.</param>
    /// <returns>The bound value.</returns>
    /// <exception cref="PythonException"><c>OverflowError</c> or <c>ValueError</c> for a value the processor cannot convert.</exception>
    internal static SqlValue Bind(object? value) => value is null ? SqlValue.Null : BindersByType[value.GetType()](value);

    /// <summary>
    /// Ports <c>processors.to_float</c> (<c>engine/_processors_cy.py</c> lines 50-53), <c>float(value)</c>, which refuses
    /// a signalling NaN (CPython 3.14.0 <c>Modules/_decimal/_decimal.c</c> line 3949).
    /// </summary>
    private static double ToFloat(PythonDecimal number) =>
        number.Kind == PythonDecimalKind.SignalingNaN
            ? throw new PythonException("ValueError", "cannot convert signaling NaN to float")
            : PythonDecimalArithmetic.ToFloat(number);

    /// <summary>
    /// Ports <c>Interval.bind_processor</c>'s <c>epoch + value</c> (<c>sql/sqltypes.py</c> lines 2368-2398): outside the
    /// years 1 to 9999 it is CPython 3.14.0's <c>OverflowError</c> (<c>Modules/_datetimemodule.c</c> line 816).
    /// </summary>
    private static DateTime EpochPlus(PythonTimeDelta interval)
    {
        long dayNumber = IntervalEpoch.DayNumber + interval.Days;
        if (dayNumber < DateOnly.MinValue.DayNumber || dayNumber > DateOnly.MaxValue.DayNumber)
        {
            throw new PythonException("OverflowError", "date value out of range");
        }

        return DateOnly.FromDayNumber((int)dayNumber).ToDateTime(TimeOnly.MinValue)
            .AddTicks((interval.Seconds * TimeSpan.TicksPerSecond) + (interval.Microseconds * TimeSpan.TicksPerMicrosecond));
    }

    /// <summary>
    /// The <c>_storage_format</c> of SQLite's <c>DATETIME</c> (<c>dialects/sqlite/base.py</c> lines 1208-1211). It has no
    /// place for a UTC offset, so an aware datetime keeps its local time and loses its offset.
    /// </summary>
    private static string StorageFormat(DateTime value) =>
        value.ToString("yyyy'-'MM'-'dd' 'HH':'mm':'ss'.'ffffff", CultureInfo.InvariantCulture);
}
