using System.Globalization;

namespace Snip.Jq.Builtins.Dates;

/// <summary>The pieces of text glibc's and Apple's <c>strftime</c> write alike.</summary>
internal static class JqUnixStrftimeText
{
    /// <summary>Gets a name by its index, or <c>?</c> for an index no name has.</summary>
    /// <param name="names">The names.</param>
    /// <param name="index">The index.</param>
    /// <returns>The name.</returns>
    public static string Name(string[] names, int index) => (uint)index < (uint)names.Length ? names[index] : "?";

    /// <summary>Gets the first three letters of <see cref="Name"/>.</summary>
    /// <param name="names">The names.</param>
    /// <param name="index">The index.</param>
    /// <returns>The abbreviated name.</returns>
    public static string Abbreviation(string[] names, int index)
    {
        string name = Name(names, index);
        return name[..Math.Min(JqEnglishNames.AbbreviationLength, name.Length)];
    }

    /// <summary>Writes a number with leading zeros, its sign counted in the width.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The least width.</param>
    /// <returns>The text.</returns>
    public static string ZeroPadded(long value, int width)
    {
        string digits = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
        return value < 0 ? "-" + digits.PadLeft(width - 1, '0') : digits.PadLeft(width, '0');
    }

    /// <summary>Writes a number with leading spaces.</summary>
    /// <param name="value">The number.</param>
    /// <param name="width">The least width.</param>
    /// <returns>The text.</returns>
    public static string SpacePadded(long value, int width) => value.ToString(CultureInfo.InvariantCulture).PadLeft(width);

    /// <summary>Gets an offset from UTC without its sign as hours and minutes, the hours in the hundreds.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>530 for five and a half hours either way.</returns>
    public static long HoursAndMinutes(TimeSpan offset)
    {
        long minutes = (long)Math.Abs(offset.TotalMinutes);
        return (minutes / 60 * 100) + (minutes % 60);
    }
}
