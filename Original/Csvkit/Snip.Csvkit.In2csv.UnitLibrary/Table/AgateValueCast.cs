using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// agate 1.14.2's <c>DataType.cast</c> for any value a table holds: a string or None goes to the type's own
/// <see cref="AgateDataType.Cast"/>; a bool, int, float or <c>Decimal</c> (from JSON, or a CSV read with
/// <c>QUOTE_NONNUMERIC</c>) takes the non-string branches of <c>Boolean.cast</c> (boolean.py lines 39-47),
/// <c>Number.cast</c> (number.py lines 61-75), <c>Text.cast</c> (<c>str(d)</c>, text.py line 32) and the
/// <c>CastError</c> <c>TimeDelta</c>, <c>Date</c> and <c>DateTime</c> raise for anything but a string.
/// </summary>
internal static class AgateValueCast
{
    /// <summary><c>column_type.cast(value)</c>.</summary>
    /// <param name="type">The data type.</param>
    /// <param name="value">The value.</param>
    /// <returns>The cast value.</returns>
    /// <exception cref="AgateCastException">The value does not cast to the type.</exception>
    public static object? Cast(AgateDataType type, object? value) => value switch
    {
        null => type.Cast(null),
        string text => type.Cast(text),
        _ => CastNonString(type, value),
    };

    /// <summary><c>column_type.test(value)</c>: whether <see cref="Cast"/> takes the value without a <c>CastError</c>.</summary>
    /// <param name="type">The data type.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the value casts.</returns>
    public static bool Test(AgateDataType type, object? value)
    {
        try
        {
            Cast(type, value);
        }
        catch (AgateCastException)
        {
            return false;
        }

        return true;
    }

    private static object? CastNonString(AgateDataType type, object value) => type switch
    {
        AgateBoolean => CastToBoolean(value),
        AgateNumber => CastToNumber(value),
        AgateText => PythonValues.Str(value),
        _ => throw new AgateCastException($"Can not parse value \"{PythonValues.Str(value)}\" as {type.GetType().Name}."),
    };

    /// <summary>boolean.py lines 41-47: a bool as it is; an int or Decimal equal to 1 or 0 as True or False.</summary>
    private static object CastToBoolean(object value) => value switch
    {
        bool flag => flag,
        BigInteger number => IntegerAsBoolean(number) ?? RefuseBoolean(value),
        PythonDecimal number => DecimalAsBoolean(number) ?? RefuseBoolean(value),
        _ => RefuseBoolean(value),
    };

    private static bool? IntegerAsBoolean(BigInteger number)
    {
        if (number.IsOne)
        {
            return true;
        }

        return number.IsZero ? false : null;
    }

    private static bool? DecimalAsBoolean(PythonDecimal number)
    {
        if (IsDecimalOne(number))
        {
            return true;
        }

        return number.Coefficient.Trim('0').Length == 0 ? false : null;
    }

    private static bool RefuseBoolean(object value) => throw new AgateCastException($"Can not convert value {PythonValues.Str(value)} to bool.");

    /// <summary>number.py lines 61-75: a Decimal as it is, an int exactly, a float by its <c>repr</c>, False and True as 0 and 1.</summary>
    private static object CastToNumber(object value) => value switch
    {
        PythonDecimal number => number,
        BigInteger number => PythonDecimal.Parse(number.ToString(CultureInfo.InvariantCulture)),
        double number => PythonDecimal.Parse(PythonFloatRepr.Repr(number)),
        bool flag => PythonDecimal.Parse(flag ? "1" : "0"),
        _ => throw new AgateCastException($"Can not parse value \"{PythonValues.Str(value)}\" as Decimal."),
    };

    /// <summary><c>Decimal == 1</c> for a finite decimal: its digits are a 1 then zeroes, and the exponent cancels the zeroes.</summary>
    private static bool IsDecimalOne(PythonDecimal number)
    {
        string significant = number.Coefficient.TrimEnd('0');
        int trailingZeroes = number.Coefficient.Length - significant.Length;
        return !number.IsNegative && significant == "1" && number.Exponent + trailingZeroes == 0;
    }
}
