using System.Globalization;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// Python's naive <c>datetime.time</c> (CPython 3.14 <c>Lib/_pydatetime.py</c>, class <c>time</c>), which openpyxl
/// gives for an Excel serial below 1 in a date format and agate's types cast only to <c>Text</c>.
/// </summary>
/// <param name="Hour">The hour, 0 to 23.</param>
/// <param name="Minute">The minute, 0 to 59.</param>
/// <param name="Second">The second, 0 to 59.</param>
/// <param name="Microsecond">The microsecond, 0 to 999999.</param>
internal sealed record PythonTime(int Hour, int Minute, int Second, int Microsecond)
{
    /// <summary>Ports <c>time.__str__</c>, which is <c>isoformat()</c>: <c>HH:MM:SS</c>, then <c>.ffffff</c> when there are microseconds.</summary>
    /// <returns>The time as Python prints it.</returns>
    public override string ToString()
    {
        string text = string.Create(CultureInfo.InvariantCulture, $"{Hour:D2}:{Minute:D2}:{Second:D2}");
        return Microsecond == 0 ? text : text + string.Create(CultureInfo.InvariantCulture, $".{Microsecond:D6}");
    }
}
