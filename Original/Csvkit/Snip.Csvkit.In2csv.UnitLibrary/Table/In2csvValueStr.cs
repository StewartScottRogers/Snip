using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// Python's <c>str()</c> of every value an in2csv table holds (from CSV, JSON, a workbook or a dBASE file), and
/// agate's <c>cast</c> of those values with it.
/// </summary>
internal static class In2csvValueStr
{
    /// <summary>Gets agate's <c>DataType.cast</c> and <c>test</c> for in2csv's values, writing them with <see cref="Str"/>.</summary>
    public static AgateValueCast Cast { get; } = new(value => Str(value));

    /// <summary>
    /// <c>str(value)</c> for every value a table holds: a date, datetime (with a space), time or timedelta as
    /// Python prints it, bytes as their <c>repr</c>, anything else as <see cref="PythonValues.Str"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>Python's text for the value.</returns>
    public static string Str(object? value) => value switch
    {
        PythonDate or PythonDateTime or PythonTime or PythonTimeDelta => value.ToString()!,
        byte[] bytes => PythonBytes.Repr(bytes),
        _ => PythonValues.Str(value),
    };
}
