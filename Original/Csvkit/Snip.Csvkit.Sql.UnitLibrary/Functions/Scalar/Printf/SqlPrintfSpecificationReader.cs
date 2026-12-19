namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// Reads one conversion after its <c>%</c> (<c>printf.html</c>): flags <c>- + space 0 # ! ,</c>, a width (digits or
/// <c>*</c>), a precision (<c>.</c> then digits or <c>*</c>), up to two <c>l</c> length modifiers, then the conversion.
/// Observed, sqlite3 3.50.4: of <c>+</c> and space the later wins; a negative <c>*</c> width left-aligns and a negative
/// <c>*</c> precision counts as positive; widths and precisions wrap as 32-bit integers (<c>%2147483648d</c> has none);
/// a flag after the width is unknown (<c>%010,d</c> ends the output).
/// </summary>
internal static class SqlPrintfSpecificationReader
{
    private static readonly Dictionary<char, Action<SqlPrintfSpecification>> Flags = new()
    {
        ['-'] = specification => specification.LeftAlign = true,
        ['+'] = specification => specification.SignPrefix = "+",
        [' '] = specification => specification.SignPrefix = " ",
        ['0'] = specification => specification.ZeroPad = true,
        ['#'] = specification => specification.Alternate = true,
        ['!'] = specification => specification.AlternateForm2 = true,
        [','] = specification => specification.Thousands = true,
    };

    /// <summary>The conversion starting at <paramref name="index"/>, moving it past; <see langword="null"/> when unknown or unfinished.</summary>
    internal static SqlPrintfSpecification? Read(string format, ref int index, SqlPrintfArguments arguments)
    {
        SqlPrintfSpecification specification = new();
        while (Flags.TryGetValue(CharacterAt(format, index), out Action<SqlPrintfSpecification>? applyFlag))
        {
            applyFlag(specification);
            index++;
        }

        ReadWidth(specification, format, ref index, arguments);
        specification.Precision = ReadPrecision(format, ref index, arguments);
        index += CharacterAt(format, index) == 'l' ? (CharacterAt(format, index + 1) == 'l' ? 2 : 1) : 0;
        char conversion = CharacterAt(format, index);
        if (!SqlPrintfConversions.IsKnown(conversion))
        {
            return null;
        }

        index++;
        specification.Conversion = conversion;
        return specification;
    }

    private static void ReadWidth(SqlPrintfSpecification specification, string format, ref int index, SqlPrintfArguments arguments)
    {
        if (CharacterAt(format, index) != '*')
        {
            specification.Width = ReadDigits(format, ref index) ?? 0;
            return;
        }

        index++;
        int width = unchecked((int)arguments.NextInteger());
        specification.LeftAlign |= width < 0;
        specification.Width = width == int.MinValue ? 0 : Math.Abs(width);
    }

    private static int? ReadPrecision(string format, ref int index, SqlPrintfArguments arguments)
    {
        if (CharacterAt(format, index) != '.')
        {
            return null;
        }

        index++;
        if (CharacterAt(format, index) != '*')
        {
            return ReadDigits(format, ref index) ?? 0;
        }

        index++;
        int precision = unchecked((int)arguments.NextInteger());
        return precision == int.MinValue ? null : Math.Abs(precision);
    }

    private static int? ReadDigits(string format, ref int index)
    {
        int? value = null;
        while (char.IsAsciiDigit(CharacterAt(format, index)))
        {
            value = unchecked(((value ?? 0) * 10) + (format[index++] - '0')) & int.MaxValue;
        }

        return value;
    }

    /// <summary>The character at <paramref name="index"/>, or U+0000 past the end (which no rule accepts).</summary>
    private static char CharacterAt(string format, int index) => index < format.Length ? format[index] : '\0';
}
