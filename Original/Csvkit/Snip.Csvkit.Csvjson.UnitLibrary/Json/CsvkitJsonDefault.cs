using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Json;

/// <summary>The <c>default</c> csvjson gives <c>json.dump</c> (csvkit 2.2.0's <c>csvkit/cli.py</c> lines 464-469).</summary>
internal static class CsvkitJsonDefault
{
    /// <summary>
    /// <c>default_str_decimal</c>: a date or datetime as its <c>isoformat()</c>, a <c>Decimal</c> as its <c>str()</c>,
    /// and <c>TypeError</c> for the one other value a row can hold, a timedelta.
    /// </summary>
    /// <param name="value">The value <c>json</c> cannot write.</param>
    /// <returns>The text written instead.</returns>
    /// <exception cref="PythonException"><c>TypeError: ... is not JSON serializable</c> for a timedelta.</exception>
    public static object? StrDecimal(object value) => value switch
    {
        PythonDate date => date.IsoFormat(),
        PythonDateTime dateTime => dateTime.IsoFormat(),
        PythonDecimal number => number.ToString(),
        _ => throw new PythonException("TypeError", $"{PythonValues.ReprTimeDelta((PythonTimeDelta)value)} is not JSON serializable"),
    };
}
