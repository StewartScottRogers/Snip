using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// The Python behaviour csvjson's values depend on: their type names, truth value and <c>float()</c>. A value is
/// <see langword="null"/> (<c>None</c>), a <see cref="bool"/>, a <see cref="BigInteger"/> (<c>int</c>), a
/// <see cref="double"/> (<c>float</c>), a <see cref="string"/>, a <see cref="List{T}"/> of values (<c>list</c>), a
/// <see cref="PythonDict"/>, or one of agate's <see cref="PythonDecimal"/>, <see cref="PythonDate"/>,
/// <see cref="PythonDateTime"/> and <see cref="PythonTimeDelta"/>.
/// </summary>
internal static class PythonValues
{
    private static readonly Dictionary<Type, string> TypeNames = new()
    {
        [typeof(bool)] = "bool",
        [typeof(BigInteger)] = "int",
        [typeof(double)] = "float",
        [typeof(string)] = "str",
        [typeof(List<object?>)] = "list",
        [typeof(PythonDict)] = "dict",
        [typeof(PythonDecimal)] = "decimal.Decimal",
        [typeof(PythonDate)] = "datetime.date",
        [typeof(PythonDateTime)] = "datetime.datetime",
        [typeof(PythonTimeDelta)] = "datetime.timedelta",
    };

    /// <summary>The type's <c>tp_name</c>, as CPython's C messages print it (<c>decimal.Decimal</c>, <c>datetime.date</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The name.</returns>
    public static string TypeName(object? value) => value is null ? "NoneType" : TypeNames[value.GetType()];

    /// <summary>The type's <c>__name__</c>, as <c>value.__class__.__name__</c> gives it (<c>Decimal</c>, <c>date</c>).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The name.</returns>
    public static string ClassName(object? value)
    {
        string typeName = TypeName(value);
        return typeName[(typeName.LastIndexOf('.') + 1)..];
    }

    /// <summary>
    /// Python's truth value of a CSV cell (<c>elif c:</c> and <c>if lon and lat</c> in csvjson.py lines 229 and
    /// 251): an empty string, zero, a zero <c>Decimal</c> and a zero <c>timedelta</c> are false; NaN, dates and
    /// non-empty strings are true.
    /// </summary>
    /// <param name="value">The value, never <see langword="null"/> here.</param>
    /// <returns>Whether Python treats it as true.</returns>
    public static bool IsTrue(object value) => value switch
    {
        bool flag => flag,
        double number => number != 0,
        string text => text.Length > 0,
        _ => IsTrueAgateValue(value),
    };

    /// <summary>The truth value of agate's values: a zero <c>Decimal</c> or <c>timedelta</c> is false, any date true.</summary>
    private static bool IsTrueAgateValue(object value) => value switch
    {
        PythonDecimal number => number.Kind != PythonDecimalKind.Finite || number.Coefficient != "0",
        PythonTimeDelta delta => delta != new PythonTimeDelta(0, 0, 0),
        _ => true,
    };

    /// <summary>
    /// <c>float(value)</c> of a CSV cell (csvjson.py lines 245-246): a string as <see cref="PythonFloat.Parse"/>
    /// reads it, a <c>Decimal</c> correctly rounded, a bool as 1.0 or 0.0.
    /// </summary>
    /// <param name="value">The cell.</param>
    /// <returns>The float.</returns>
    /// <exception cref="PythonException">
    /// <c>ValueError</c> for text that is not a number or a signalling NaN; <c>TypeError</c> for <c>None</c>, a date or a timedelta.
    /// </exception>
    public static double ToFloat(object? value) => value switch
    {
        string text => PythonFloat.Parse(text),
        double number => number,
        bool flag => flag ? 1 : 0,
        PythonDecimal number => DecimalToFloat(number),
        _ => throw new PythonException("TypeError", $"float() argument must be a string or a real number, not '{TypeName(value)}'"),
    };

    /// <summary><c>float(Decimal)</c> (<c>Decimal.__float__</c>): NaN for a quiet NaN, the infinities, else the correctly rounded value.</summary>
    /// <param name="number">The decimal.</param>
    /// <returns>The float.</returns>
    /// <exception cref="PythonException"><c>ValueError: cannot convert signaling NaN to float</c>.</exception>
    public static double DecimalToFloat(PythonDecimal number)
    {
        ArgumentNullException.ThrowIfNull(number);
        double sign = number.IsNegative ? -1 : 1;
        return number.Kind switch
        {
            PythonDecimalKind.SignalingNaN => throw new PythonException("ValueError", "cannot convert signaling NaN to float"),
            PythonDecimalKind.QuietNaN => double.NaN,
            PythonDecimalKind.Infinity => sign * double.PositiveInfinity,
            _ => double.Parse(number.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture),
        };
    }

    /// <summary><c>repr(value)</c> of a value <c>json.dump</c> cannot write: a <c>timedelta</c> (<c>timedelta.__repr__</c>).</summary>
    /// <param name="delta">The timedelta.</param>
    /// <returns>Such as <c>datetime.timedelta(days=1, seconds=5)</c>, or <c>datetime.timedelta(0)</c>.</returns>
    public static string ReprTimeDelta(PythonTimeDelta delta)
    {
        ArgumentNullException.ThrowIfNull(delta);
        List<string> arguments = [];
        if (delta.Days != 0)
        {
            arguments.Add(string.Create(CultureInfo.InvariantCulture, $"days={delta.Days}"));
        }

        if (delta.Seconds != 0)
        {
            arguments.Add(string.Create(CultureInfo.InvariantCulture, $"seconds={delta.Seconds}"));
        }

        if (delta.Microseconds != 0)
        {
            arguments.Add(string.Create(CultureInfo.InvariantCulture, $"microseconds={delta.Microseconds}"));
        }

        return "datetime.timedelta(" + (arguments.Count == 0 ? "0" : string.Join(", ", arguments)) + ")";
    }
}
