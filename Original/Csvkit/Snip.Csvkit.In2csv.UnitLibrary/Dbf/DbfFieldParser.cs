using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>
/// dbfread 2.0.7's <c>FieldParser</c> (<c>dbfread/field_parser.py</c>): each field type's bytes as a Python value,
/// text decoded with the table's encoding and memo fields looked up in the memo file.
/// </summary>
/// <param name="encoding">The table's Python codec.</param>
/// <param name="databaseVersion">The header's version byte; Visual FoxPro (0x30 to 0x32) stores a <c>B</c> field as a double.</param>
/// <param name="memoFile">The memo file, or <see langword="null"/> when the table has no memo field.</param>
internal sealed class DbfFieldParser(string encoding, int databaseVersion, DbfMemoFile? memoFile)
{
    private const int JulianDayOffset = 1721425;
    private const int MaxOrdinal = 3652059;


    /// <summary>Each type's <c>parse</c> method; built in a static initialiser, whose delegates the compiler does not cache.</summary>
    private static readonly Dictionary<char, Func<DbfFieldParser, byte[], object?>> Parsers = new()
    {
        ['C'] = (parser, data) => parser.DecodeText(TrimEnd(data, "\0 ")),
        ['V'] = (parser, data) => parser.DecodeText(TrimEnd(data, "\0 ")),
        ['D'] = (_, data) => ParseDate(data),
        ['F'] = (_, data) => ParseFloat(data),
        ['I'] = (_, data) => ParseInteger(data),
        ['+'] = (_, data) => ParseInteger(data),
        ['L'] = (_, data) => ParseLogical(data),
        ['M'] = (parser, data) => parser.ParseMemo(data),
        ['N'] = (_, data) => ParseNumeric(data),
        ['O'] = (_, data) => ParseDouble(data),
        ['T'] = (_, data) => ParseTime(data),
        ['@'] = (_, data) => ParseTime(data),
        ['Y'] = (_, data) => ParseCurrency(data),
        ['B'] = (parser, data) => parser.ParseBinary(data),
        ['G'] = (parser, data) => parser.RawMemo(data),
        ['P'] = (parser, data) => parser.RawMemo(data),
    };

    /// <summary>The field types <c>FieldParser</c> has a <c>parse</c> method for.</summary>
    public const string SupportedTypes = "0BCDFGILMNOPTVY+@";

    /// <summary><c>decode_text(data)</c>: the bytes in the table's encoding, strictly.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The text.</returns>
    /// <exception cref="DecoderFallbackException">The bytes are not in the encoding (<c>UnicodeDecodeError</c>).</exception>
    public string DecodeText(byte[] data) => PythonCodecs.Decode(data, encoding);

    /// <summary><c>parse(field, data)</c>: the type's <c>parse</c> method; <c>0</c> (flags) gives the bytes themselves.</summary>
    /// <param name="field">The field.</param>
    /// <param name="data">The field's bytes in the record.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException">What dbfread raises for bytes the type cannot read.</exception>
    public object? Parse(DbfField field, byte[] data) =>
        Parsers.TryGetValue(field.Type, out Func<DbfFieldParser, byte[], object?>? parse) ? parse(this, data) : data;
    private static object ParseInteger(byte[] data) => (BigInteger)BinaryPrimitives.ReadInt32LittleEndian(DbfBytes.Exactly(data, 4));

    private static object ParseDouble(byte[] data) => BinaryPrimitives.ReadDoubleLittleEndian(DbfBytes.Exactly(data, 8));

    /// <summary><c>parseB</c>: a double in Visual FoxPro (versions 0x30 to 0x32), else a binary memo.</summary>
    private object? ParseBinary(byte[] data) => databaseVersion is >= 0x30 and <= 0x32 ? ParseDouble(data) : RawMemo(data);

    /// <summary><c>parseB</c>, <c>parseG</c> and <c>parseP</c>: the memo's bytes, undecoded.</summary>
    private byte[]? RawMemo(byte[] data) => memoFile?.Get(MemoIndex(data))?.Bytes;

    /// <summary><c>parseD</c>: <c>YYYYMMDD</c>; spaces and zeroes only are None.</summary>
    private static PythonDate? ParseDate(byte[] data)
    {
        PythonDate? date = ValidDate(Integer(Slice(data, 0, 4)), Integer(Slice(data, 4, 6)), Integer(Slice(data, 6, 8)));
        if (date is not null)
        {
            return date;
        }

        return Trim(data, " 0").Length == 0 ? null : throw new PythonException("ValueError", $"invalid date {PythonBytes.Repr(data)}");
    }

    private static byte[] Slice(byte[] data, int start, int end) => data[Math.Min(start, data.Length)..Math.Min(end, data.Length)];

    /// <summary><c>datetime.date(year, month, day)</c>, or <see langword="null"/> where it raises <c>ValueError</c>.</summary>
    private static PythonDate? ValidDate(BigInteger? year, BigInteger? month, BigInteger? day)
    {
        if (year is null || month is null || day is null)
        {
            return null;
        }

        try
        {
            return new PythonDate(new DateOnly(ToInt(year.Value), ToInt(month.Value), ToInt(day.Value)));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static int ToInt(BigInteger value) => (int)BigInteger.Clamp(value, int.MinValue, int.MaxValue);

    /// <summary><c>parseF</c>: stripped of whitespace and <c>*</c> padding; empty is None.</summary>
    private static double? ParseFloat(byte[] data)
    {
        byte[] stripped = Trim(Trim(data, " \t\n\r\v\f"), "*");
        return stripped.Length == 0 ? null : Float(stripped);
    }

    /// <summary><c>parseN</c>: an int, None when blank, else a float with <c>,</c> read as <c>.</c>.</summary>
    private static object? ParseNumeric(byte[] data)
    {
        byte[] stripped = Trim(Trim(data, " \t\n\r\v\f"), "*");
        if (Integer(stripped) is { } integer)
        {
            return integer;
        }

        return Trim(stripped, " \t\n\r\v\f").Length == 0 ? null : Float([.. stripped.Select(value => value == (byte)',' ? (byte)'.' : value)]);
    }

    /// <summary><c>parseL</c>: Python's <c>data in b'TtYy'</c> is a substring test, so empty data is True.</summary>
    private static bool? ParseLogical(byte[] data)
    {
        string text = Encoding.Latin1.GetString(data);
        if ("TtYy".Contains(text, StringComparison.Ordinal))
        {
            return true;
        }

        if ("FfNn".Contains(text, StringComparison.Ordinal))
        {
            return false;
        }

        return "? ".Contains(text, StringComparison.Ordinal) ? null : throw new PythonException("ValueError", $"Illegal value for logical field: {PythonBytes.Repr(data)}");
    }

    /// <summary><c>parseM</c>: the memo, decoded unless Visual FoxPro marks it binary.</summary>
    private object? ParseMemo(byte[] data)
    {
        DbfMemo? memo = memoFile?.Get(MemoIndex(data));
        if (memo is null)
        {
            return null;
        }

        return memo.IsBinary ? memo.Bytes : DecodeText(memo.Bytes);
    }

    /// <summary><c>_parse_memo_index</c>: four bytes little-endian, else the digits; blank is 0.</summary>
    private static long MemoIndex(byte[] data)
    {
        if (data.Length == 4)
        {
            return BinaryPrimitives.ReadUInt32LittleEndian(data);
        }

        if (Integer(data) is { } index)
        {
            return (long)BigInteger.Clamp(index, long.MinValue, long.MaxValue);
        }

        return Trim(data, " \0").Length == 0 ? 0 : throw new PythonException("ValueError", $"Memo index is not an integer: {PythonBytes.Repr(data)}");
    }

    /// <summary><c>parseT</c>: a Julian day and milliseconds since midnight; blank or day 0 is None.</summary>
    private static PythonDateTime? ParseTime(byte[] data)
    {
        if (Trim(data, " \t\n\r\v\f").Length == 0)
        {
            return null;
        }

        byte[] exact = DbfBytes.Exactly(data, 8);
        long day = BinaryPrimitives.ReadUInt32LittleEndian(exact);
        long milliseconds = BinaryPrimitives.ReadUInt32LittleEndian(exact.AsSpan(4));
        if (day == 0)
        {
            return null;
        }

        long ordinal = day - JulianDayOffset;
        if (ordinal < 1)
        {
            throw new PythonException("ValueError", "ordinal must be >= 1");
        }

        if (ordinal > MaxOrdinal)
        {
            throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"year {YearOfOrdinal(ordinal)} is out of range"));
        }

        DateTime start = DateTime.MinValue.AddDays(ordinal - 1);
        return milliseconds * TimeSpan.TicksPerMillisecond > DateTime.MaxValue.Ticks - start.Ticks
            ? throw new PythonException("OverflowError", "date value out of range")
            : new PythonDateTime(start.AddTicks(milliseconds * TimeSpan.TicksPerMillisecond), null);
    }

    /// <summary><c>_ord2ymd</c>'s year of a proleptic Gregorian ordinal.</summary>
    private static long YearOfOrdinal(long ordinal)
    {
        long days = ordinal - 1;
        long cycles400 = days / 146097;
        days %= 146097;
        long cycles100 = days / 36524;
        days %= 36524;
        long cycles4 = days / 1461;
        days %= 1461;
        long years = days / 365;
        long year = (cycles400 * 400) + (cycles100 * 100) + (cycles4 * 4) + years + 1;
        return cycles100 == 4 || years == 4 ? year - 1 : year;
    }

    /// <summary><c>parseY</c>: an eight-byte integer of ten-thousandths, as <c>Decimal(value) / 10000</c>.</summary>
    private static PythonDecimal ParseCurrency(byte[] data)
    {
        long value = BinaryPrimitives.ReadInt64LittleEndian(DbfBytes.Exactly(data, 8));
        decimal quotient = value / 10000m;
        string text = quotient.ToString(CultureInfo.InvariantCulture);
        text = text.Contains('.', StringComparison.Ordinal) ? text.TrimEnd('0').TrimEnd('.') : text;
        return PythonDecimal.Parse(text);
    }

    private static BigInteger? Integer(byte[] data) => PythonNumberText.ParseInteger(Encoding.Latin1.GetString(data));

    private static double Float(byte[] data) =>
        PythonNumberText.ParseFloat(Encoding.Latin1.GetString(data))
        ?? throw new PythonException("ValueError", $"could not convert string to float: {PythonBytes.Repr(data)}");

    private static byte[] Trim(byte[] data, string characters) => TrimEnd(TrimStart(data, characters), characters);

    private static byte[] TrimStart(byte[] data, string characters)
    {
        int start = 0;
        while (start < data.Length && characters.Contains((char)data[start], StringComparison.Ordinal))
        {
            start++;
        }

        return data[start..];
    }

    private static byte[] TrimEnd(byte[] data, string characters)
    {
        int end = data.Length;
        while (end > 0 && characters.Contains((char)data[end - 1], StringComparison.Ordinal))
        {
            end--;
        }

        return data[..end];
    }
}
