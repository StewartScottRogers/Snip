namespace Snip.Gdu.Scanner.Archives;

/// <summary>Reads the numbers in a tar header as Go's <c>archive/tar</c> does: octal digits, or two's complement when the first bit is set.</summary>
internal static class TarNumber
{
    /// <summary>Reads a number in either form.</summary>
    /// <param name="field">The header's field.</param>
    /// <returns>The number, or <see langword="null"/> when the field holds none or one over 64 bits.</returns>
    public static long? Parse(ReadOnlySpan<byte> field) => (field[0] & 0x80) != 0 ? ParseBinary(field) : ParseOctal(field);

    /// <summary>Reads octal digits, with spaces and NULs around them; an empty field is 0.</summary>
    /// <param name="field">The header's field, of at most 21 bytes.</param>
    /// <returns>The number, or <see langword="null"/> when another character stands among the digits.</returns>
    public static long? ParseOctal(ReadOnlySpan<byte> field)
    {
        ReadOnlySpan<byte> digits = field.Trim(" \0"u8);
        int end = digits.IndexOf((byte)0);
        digits = end < 0 ? digits : digits[..end];
        long number = 0;
        foreach (byte digit in digits)
        {
            if (digit is < (byte)'0' or > (byte)'7')
            {
                return null;
            }

            number = (number << 3) | (long)(digit - '0');
        }

        return number;
    }

    // The second bit is the sign; a negative number is read as the inverse of its inverted bits.
    private static long? ParseBinary(ReadOnlySpan<byte> field)
    {
        bool isNegative = (field[0] & 0x40) != 0;
        byte inversion = isNegative ? (byte)0xff : (byte)0;
        ulong number = (ulong)((field[0] ^ inversion) & 0x7f);
        foreach (byte value in field[1..])
        {
            if (number >> 56 != 0)
            {
                return null;
            }

            number = (number << 8) | (byte)(value ^ inversion);
        }

        if (number > long.MaxValue)
        {
            return null;
        }

        return isNegative ? ~(long)number : (long)number;
    }
}
