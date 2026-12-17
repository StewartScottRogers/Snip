using System.Globalization;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>Python's <c>datetime.date</c> (CPython 3.14 <c>Lib/_pydatetime.py</c>, class <c>date</c>).</summary>
/// <param name="Value">The calendar date, year 1 to 9999 as Python allows.</param>
public sealed record PythonDate(DateOnly Value)
{
    /// <summary>Ports <c>date.isoformat</c>: <c>"%04d-%02d-%02d" % (year, month, day)</c>.</summary>
    /// <returns>The date as <c>YYYY-MM-DD</c>.</returns>
    public string IsoFormat() => Format(Value);

    /// <summary>Ports <c>date.__str__</c>, which is <c>isoformat()</c>.</summary>
    /// <returns>The date as <c>YYYY-MM-DD</c>.</returns>
    public override string ToString() => IsoFormat();

    /// <summary>Formats a date as <c>date.isoformat</c> does.</summary>
    /// <param name="value">The date.</param>
    /// <returns>The date as <c>YYYY-MM-DD</c>.</returns>
    internal static string Format(DateOnly value) =>
        string.Create(CultureInfo.InvariantCulture, $"{value.Year:D4}-{value.Month:D2}-{value.Day:D2}");
}
