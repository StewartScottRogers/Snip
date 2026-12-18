using System.Globalization;

namespace Snip.Csvkit.Csvstat;

/// <summary>Python's <c>str()</c> of a statistic or a column value.</summary>
public static class CsvstatValueText
{
    /// <summary>
    /// <c>str(value)</c>: <c>None</c>, <c>True</c> or <c>False</c>, an <see cref="int"/>'s digits, a string as it is, and
    /// a decimal, date, datetime or timedelta as its own <c>__str__</c> (their <see cref="object.ToString"/>).
    /// </summary>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The text.</returns>
    public static string Str(object? value) => value switch
    {
        null => "None",
        bool flag => flag ? "True" : "False",
        int number => number.ToString(CultureInfo.InvariantCulture),
        _ => value.ToString()!,
    };
}
