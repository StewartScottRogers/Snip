using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// builtin.c's <c>jv2tm</c>: reads jq's broken-down time array into C's fields. Up to eight leading elements are
/// read (year as written, month, day, hours, minutes, seconds, day of the week, day of the year); a shorter array
/// leaves the rest 0 and anything after the eighth is ignored. Each number is truncated toward zero and clamped to
/// an <see cref="int"/>.
/// </summary>
internal static class JqTimeArray
{
    private const int FieldCount = 8;

    /// <summary>Reads the fields of an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="time">The fields, when every element read is a number other than NaN.</param>
    /// <returns>Whether they all are.</returns>
    public static bool TryRead(JqArray array, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        int[] fields = new int[FieldCount];
        time = null;
        for (int index = 0; index < Math.Min(FieldCount, array.Elements.Count); index++)
        {
            if (array.Elements[index] is not JqNumber number || double.IsNaN(number.Value))
            {
                return false;
            }

            fields[index] = Clamp(index == 0 ? number.Value - 1900 : number.Value);
        }

        time = new JqBrokenDownTime
        {
            Year = fields[0],
            Month = fields[1],
            Day = fields[2],
            Hour = fields[3],
            Minute = fields[4],
            Second = fields[5],
            WeekDay = fields[6],
            YearDay = fields[7],
        };
        return true;
    }

    private static int Clamp(double value)
    {
        if (value < int.MinValue)
        {
            return int.MinValue;
        }

        return value > int.MaxValue ? int.MaxValue : (int)value;
    }
}
