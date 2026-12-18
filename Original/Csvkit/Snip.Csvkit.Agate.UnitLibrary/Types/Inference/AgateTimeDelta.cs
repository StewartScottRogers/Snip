using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.TimeParse;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>agate's <c>TimeDelta</c> data type (<c>agate/data_types/time_delta.py</c>), casting to <see cref="PythonTimeDelta"/>.</summary>
/// <param name="nullValues">The null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
public sealed class AgateTimeDelta(IEnumerable<string>? nullValues = null) : AgateDataType(nullValues)
{
    /// <summary>
    /// Ports <c>TimeDelta.cast</c> for a string (time_delta.py, lines 13-40): strip; a null value is
    /// <c>None</c>; <c>pytimeparse.parse(d)</c>'s seconds become <c>datetime.timedelta(seconds=seconds)</c>.
    /// </summary>
    /// <remarks>
    /// Lines 34-35's <c>except AttributeError</c> is left out: <c>pytimeparse.parse</c> raises it only for a
    /// value that is not a <c>str</c>, and this cast takes only strings.
    /// </remarks>
    /// <param name="value">The value, <see langword="null"/> for <c>None</c>.</param>
    /// <returns>A <see cref="PythonTimeDelta"/>, or <see langword="null"/> for <c>None</c>.</returns>
    /// <exception cref="AgateCastException"><c>Can not parse value "%s" to as timedelta.</c></exception>
    /// <exception cref="PythonException">The <c>OverflowError</c> of seconds <c>timedelta</c> cannot hold.</exception>
    public override object? Cast(string? value)
    {
        if (value is null)
        {
            return null;
        }

        string d = PythonStrings.Strip(value);
        if (IsNullValue(PythonStrings.Lower(d)))
        {
            return null;
        }

        PyTimeParseSeconds seconds = PyTimeParse.Parse(d)
            ?? throw new AgateCastException($"Can not parse value \"{d}\" to as timedelta.");
        return PythonTimeDeltaSeconds.FromSeconds(seconds);
    }
}
