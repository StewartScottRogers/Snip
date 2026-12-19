using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>DataType.cast</c> and <c>test</c> for any value a table is given: a string or None goes to the
/// type's own <see cref="AgateDataType.Cast"/>; a bool, int, float or <c>Decimal</c> (a float from a reader under
/// <c>QUOTE_NONNUMERIC</c>, or a value from JSON, a workbook or a dBASE file) takes the non-string branches of
/// <c>Boolean.cast</c> (boolean.py lines 39-47), <c>Number.cast</c> (number.py lines 61-75) and <c>Text.cast</c>
/// (<c>str(d)</c>, text.py line 32); a <c>timedelta</c>, <c>date</c> or <c>datetime</c> the first lines of
/// <c>TimeDelta.cast</c>, <c>Date.cast</c> (<c>type(d) is date</c>) and <c>DateTime.cast</c> (a <c>date</c> combined
/// with midnight, date_time.py lines 61-64); anything else is a <c>CastError</c>.
/// </summary>
/// <param name="str">Python's <c>str()</c> of a value that is not a string, for <c>Text</c> and for the <c>CastError</c> texts.</param>
public sealed class AgateValueCast(Func<object, string> str)
{
    /// <summary>Gets the cast for the values a CSV reader gives: strings, None and floats, a float written as its <c>repr</c>.</summary>
    public static AgateValueCast ForCsv { get; } = new(PythonText.Str);

    /// <summary><c>column_type.cast(value)</c>.</summary>
    /// <param name="type">The data type.</param>
    /// <param name="value">The value.</param>
    /// <returns>The cast value.</returns>
    /// <exception cref="AgateCastException">The value does not cast to the type.</exception>
    public object? Cast(AgateDataType type, object? value)
    {
        ArgumentNullException.ThrowIfNull(type);
        return value is null or string ? type.Cast((string?)value) : CastNonString(type, value);
    }

    /// <summary><c>column_type.test(value)</c>: whether <see cref="Cast"/> takes the value without a <c>CastError</c>.</summary>
    /// <param name="type">The data type.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the value casts.</returns>
    public bool Test(AgateDataType type, object? value)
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

    private object? CastNonString(AgateDataType type, object value) => type switch
    {
        AgateBoolean => CastToBoolean(value),
        AgateNumber => CastToNumber(value),
        AgateText => str(value),
        _ => CastToTemporal(type, value),
    };

    private object CastToTemporal(AgateDataType type, object value) => type switch
    {
        AgateTimeDelta => value is PythonTimeDelta ? value : Refuse(value, "timedelta"),
        AgateDate => value is PythonDate ? value : Refuse(value, "date"),
        AgateDateTime => CastToDateTime(value),
        _ => Refuse(value, type.GetType().Name),
    };

    private object Refuse(object value, string typeName) =>
        throw new AgateCastException($"Can not parse value \"{str(value)}\" as {typeName}.");

    /// <summary>date_time.py lines 59-64: a datetime as it is, a date at midnight.</summary>
    private object CastToDateTime(object value) => value switch
    {
        PythonDateTime dateTime => dateTime,
        PythonDate date => new PythonDateTime(date.Value.ToDateTime(TimeOnly.MinValue), null),
        _ => Refuse(value, "datetime"),
    };

    /// <summary>boolean.py lines 41-47: a bool as it is; an int or Decimal equal to 1 or 0 as True or False.</summary>
    private object CastToBoolean(object value) => value switch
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

    private bool RefuseBoolean(object value) => throw new AgateCastException($"Can not convert value {str(value)} to bool.");

    /// <summary>number.py lines 61-75: a Decimal as it is, an int exactly, a float by its <c>repr</c>, False and True as 0 and 1.</summary>
    private object CastToNumber(object value) => value switch
    {
        PythonDecimal number => number,
        BigInteger number => PythonDecimal.Parse(number.ToString(CultureInfo.InvariantCulture)),
        double number => PythonDecimal.Parse(PythonFloat.Repr(number)),
        bool flag => PythonDecimal.Parse(flag ? "1" : "0"),
        _ => throw new AgateCastException($"Can not parse value \"{str(value)}\" as Decimal."),
    };

    /// <summary><c>Decimal == 1</c> for a finite decimal: its digits are a 1 then zeroes, and the exponent cancels the zeroes.</summary>
    private static bool IsDecimalOne(PythonDecimal number)
    {
        string significant = number.Coefficient.TrimEnd('0');
        int trailingZeroes = number.Coefficient.Length - significant.Length;
        return !number.IsNegative && significant == "1" && number.Exponent + trailingZeroes == 0;
    }
}
