using System.Globalization;

namespace Snip.Diff;

/// <summary>
/// The <c>printf</c> conversion a group or line format writes a number with: <c>%[-'0]*width.precision</c> and <c>d</c>,
/// <c>o</c>, <c>x</c> or <c>X</c>. As in the pinned diff, a width or precision past <see cref="int.MaxValue"/> writes nothing.
/// </summary>
/// <param name="Flags">The flags as written.</param>
/// <param name="Width">The least columns.</param>
/// <param name="Precision">The least digits, or <see langword="null"/>.</param>
/// <param name="Conversion">The conversion's letter.</param>
internal sealed record PrintfSpec(string Flags, long Width, long? Precision, char Conversion)
{
    private bool WritesNothing => Width > int.MaxValue || Precision > int.MaxValue;

    /// <summary>The most columns the conversion can pad a number to.</summary>
    public long Padding => WritesNothing ? 0 : Math.Max(Width, Precision ?? 0);

    /// <summary>Writes a number, which is never negative.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Its text.</returns>
    public string Format(long value)
    {
        if (WritesNothing)
        {
            return string.Empty;
        }

        string digits = Precise(Digits(value), value);
        int width = (int)Width;
        if (Flags.Contains('-', StringComparison.Ordinal))
        {
            return digits.PadRight(width);
        }

        // A precision turns the 0 flag off.
        return digits.PadLeft(width, Precision is null && Flags.Contains('0', StringComparison.Ordinal) ? '0' : ' ');
    }

    private string Digits(long value) => Conversion switch
    {
        'o' => Convert.ToString(value, 8),
        'x' => value.ToString("x", CultureInfo.InvariantCulture),
        'X' => value.ToString("X", CultureInfo.InvariantCulture),
        _ => value.ToString(CultureInfo.InvariantCulture),
    };

    private string Precise(string digits, long value) => Precision switch
    {
        null => digits,
        0 when value == 0 => string.Empty,
        long precision => digits.PadLeft((int)precision, '0'),
    };
}
