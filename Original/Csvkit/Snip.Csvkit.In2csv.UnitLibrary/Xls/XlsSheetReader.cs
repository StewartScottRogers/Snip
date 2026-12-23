using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// Reads one worksheet's records into its cells: xlrd 2.0.2's <c>Sheet.read</c> (<c>sheet.py</c> lines 789-1508) as it
/// runs for a BIFF5 to BIFF8 workbook without <c>formatting_info</c>. Records that only carry formatting, hyperlinks,
/// drawings and notes are passed over, so damage in them, which xlrd refuses, does not matter.
/// </summary>
internal sealed class XlsSheetReader
{
    private const int EndOfFile = 0x000A;
    private const int Continue = 0x003C;
    private const int StringResult = 0x0207;
    private const int StringResultBiff2 = 0x0007;
    private const int SharedFormula = 0x04BC;
    private const int ArrayFormula = 0x0221;

    /// <summary>The records that may stand between a formula and its string, with the fields xlrd unpacks from each.</summary>
    private static readonly Dictionary<int, int> FormulaCompanions = new()
    {
        [SharedFormula] = 10,
        [ArrayFormula] = 14,
        [0x0236] = 0,
        [0x0037] = 0,
        [0x0021] = 0,
        [0x0036] = 0,
    };

    private static readonly Dictionary<int, Action<XlsSheetReader, XlsRecord>> Handlers = new()
    {
        [0x0203] = static (reader, record) => reader.ReadNumber(record.Data),
        [0x027E] = static (reader, record) => reader.ReadRk(record.Data),
        [0x00BD] = static (reader, record) => reader.ReadMultipleRk(record.Data),
        [0x00FD] = static (reader, record) => reader.ReadSharedString(record.Data),
        [0x0204] = static (reader, record) => reader.ReadLabel(record.Data),
        [0x00D6] = static (reader, record) => reader.ReadRichString(record.Data),
        [0x0205] = static (reader, record) => reader.ReadBooleanOrError(record.Data),
        [0x0006] = static (reader, record) => reader.ReadFormula(record.Data),
        [0x0206] = static (reader, record) => reader.ReadFormula(record.Data),
        [0x0406] = static (reader, record) => reader.ReadFormula(record.Data),
        [0x0200] = static (reader, record) => reader.ReadDimensions(record),
        [0x0000] = static (reader, record) => reader.ReadDimensions(record),
        [0x008C] = static (reader, record) => reader.book.SetCountry(record.Data),
        [0x0099] = static (reader, record) => reader.CheckStandardWidth(record),
        [0x0225] = static (reader, record) => reader.CheckDefaultRowHeight(record),
        [0x00A0] = static (reader, record) => reader.CheckZoom(record.Data),
        [0x0809] = static (reader, record) => reader.SkipEmbeddedStream(record),
        [0x0409] = static (reader, record) => reader.SkipEmbeddedStream(record),
        [0x0209] = static (reader, record) => reader.SkipEmbeddedStream(record),
        [0x0009] = static (reader, record) => reader.SkipEmbeddedStream(record),
    };

    private readonly XlsWorkbook book;
    private readonly XlsRecordReader records;
    private readonly int number;
    private readonly XlsSheet sheet;

    private XlsSheetReader(XlsWorkbook book, XlsRecordReader records, int number)
    {
        this.book = book;
        this.records = records;
        this.number = number;
        sheet = new XlsSheet(book.SheetNames[number], book.IsUnicode ? 65536 : 16384);
    }

    /// <summary>Reads the worksheet whose <c>BOF</c> record was just read.</summary>
    /// <param name="book">The workbook.</param>
    /// <param name="records">Its records.</param>
    /// <param name="number">The sheet's index.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="Agate.Csv.PythonException">What xlrd or CPython raises for a damaged sheet.</exception>
    public static XlsSheet Read(XlsWorkbook book, XlsRecordReader records, int number)
    {
        XlsSheetReader reader = new(book, records, number);
        for (XlsRecord record = records.Read(); record.Code != EndOfFile; record = records.Read())
        {
            if (Handlers.TryGetValue(record.Code, out Action<XlsSheetReader, XlsRecord>? handle))
            {
                handle(reader, record);
            }
        }

        return reader.sheet;
    }

    /// <summary><c>unpack_RK</c>: a 30-bit integer or the top 30 bits of a double, either perhaps divided by 100.</summary>
    /// <param name="data">The record's data.</param>
    /// <param name="position">The value's position.</param>
    /// <returns>The number.</returns>
    internal static double UnpackRk(byte[] data, int position)
    {
        bool isInteger = (XlsBytes.At(data, position) & 2) != 0;
        if (!isInteger && data.Length - position < 4)
        {
            throw XlsErrors.Struct(8);
        }

        int raw = XlsBytes.Int32(data, position);
        double value = isInteger ? raw >> 2 : BitConverter.Int64BitsToDouble((long)(raw & ~3) << 32);
        return (raw & 1) != 0 ? value / 100.0 : value;
    }

    private void ReadNumber(byte[] data)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, 14);
        PutNumber(fields, BinaryPrimitives.ReadDoubleLittleEndian(fields[6..]));
    }

    private void ReadRk(byte[] data) => PutNumber(XlsBytes.Fields(data, 0, 6), UnpackRk(data, 6));

    /// <summary><c>MULRK</c>: a run of cells in one row, the last column at the record's end.</summary>
    private void ReadMultipleRk(byte[] data)
    {
        ReadOnlySpan<byte> start = XlsBytes.Fields(data, 0, 4);
        int row = XlsBytes.UInt16(start);
        int last = XlsBytes.UInt16(data, Math.Max(0, data.Length - 2));
        int position = 4;
        for (int column = XlsBytes.UInt16(start[2..]); column <= last; column++)
        {
            int format = XlsBytes.UInt16(data, position);
            double value = UnpackRk(data, position + 2);
            sheet.Put(row, column, new XlsCell(book.NumberType(format), value));
            position += 6;
        }
    }

    /// <summary><c>LABELSST</c>: a shared string by its index, a negative one counting from the end as Python's do.</summary>
    private void ReadSharedString(byte[] data)
    {
        if (data.Length != 10)
        {
            throw XlsErrors.Struct(10);
        }

        int index = XlsBytes.Int32(data, 6);
        int position = index < 0 ? index + book.SharedStrings.Count : index;
        if (position < 0 || position >= book.SharedStrings.Count)
        {
            throw XlsErrors.Index("list");
        }

        PutText(data, book.SharedStrings[position]);
    }

    private void ReadLabel(byte[] data)
    {
        XlsBytes.Fields(data, 0, 6);
        PutText(data, book.IsUnicode ? XlsText.UnpackUnicode(data, 6, 2) : XlsText.UnpackString(data, 6, book.Encoding.Name, 2).Text);
    }

    /// <summary><c>RSTRING</c>: a string and its formatting runs, which must fill the record.</summary>
    private void ReadRichString(byte[] data)
    {
        XlsBytes.Fields(data, 0, 6);
        (string text, long end) = book.IsUnicode ? XlsText.UnpackUnicodeWithEnd(data, 6) : XlsText.UnpackString(data, 6, book.Encoding.Name, 2);
        if (end < 0)
        {
            throw XlsErrors.Struct(2);
        }

        long runsEnd = FormattingRunsEnd(data, end);
        if (runsEnd > data.Length)
        {
            throw XlsErrors.Struct(book.IsUnicode ? 4 : 2);
        }

        if (runsEnd < data.Length)
        {
            throw XlsErrors.Assertion();
        }

        PutText(data, text);
    }

    private long FormattingRunsEnd(byte[] data, long start) =>
        book.IsUnicode ? start + 2 + (4L * XlsBytes.UInt16(data, start)) : start + 1 + (2L * XlsBytes.At(data, start));

    private void ReadBooleanOrError(byte[] data)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, 8);
        XlsCellType type = fields[7] switch
        {
            0 => XlsCellType.Boolean,
            1 => XlsCellType.Error,
            _ => throw XlsErrors.Index("tuple"),
        };
        Put(fields, new XlsCell(type, new BigInteger(fields[6])));
    }

    /// <summary><c>FORMULA</c>: the result Excel saved, a number unless its last two bytes are <c>0xFFFF</c>.</summary>
    private void ReadFormula(byte[] data)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, 16);
        if (fields[12] != 0xFF || fields[13] != 0xFF)
        {
            PutNumber(fields, BinaryPrimitives.ReadDoubleLittleEndian(fields[6..]));
            return;
        }

        Put(fields, fields[6] switch
        {
            0 => new XlsCell(XlsCellType.Text, ReadFormulaString()),
            1 => new XlsCell(XlsCellType.Boolean, new BigInteger(fields[8])),
            2 => new XlsCell(XlsCellType.Error, new BigInteger(fields[8])),
            3 => new XlsCell(XlsCellType.Text, string.Empty),
            _ => throw XlsErrors.Xlrd(string.Create(CultureInfo.InvariantCulture, $"unexpected special case (0x{fields[6]:x2}) in FORMULA")),
        });
    }

    /// <summary>The <c>STRING</c> record after a formula, a shared or array formula's record perhaps before it.</summary>
    private string ReadFormulaString()
    {
        XlsRecord record = records.Read();
        if (IsString(record.Code))
        {
            return ReadStringRecords(record.Data);
        }

        if (!FormulaCompanions.TryGetValue(record.Code, out int size))
        {
            throw XlsErrors.Xlrd(string.Create(CultureInfo.InvariantCulture, $"Expected SHRFMLA, ARRAY, TABLEOP* or STRING record; found 0x{record.Code:x4}"));
        }

        XlsBytes.Fields(record.Data, 0, size);
        record = records.Read();
        return IsString(record.Code)
            ? ReadStringRecords(record.Data)
            : throw XlsErrors.Xlrd(string.Create(CultureInfo.InvariantCulture, $"Expected STRING record; found 0x{record.Code:x4}"));
    }

    private static bool IsString(int code) => code is StringResult or StringResultBiff2;

    /// <summary><c>string_record_contents</c> (lines 1510-1538): a string whose rest may be in <c>CONTINUE</c> records, counted in code points.</summary>
    private string ReadStringRecords(byte[] data)
    {
        int expected = XlsBytes.UInt16(data, 0);
        int offset = 2;
        int found = 0;
        StringBuilder text = new();
        while (true)
        {
            string part = ReadStringPart(data, offset);
            text.Append(part);
            found += part.EnumerateRunes().Count();
            if (found == expected)
            {
                return text.ToString();
            }

            if (found > expected)
            {
                throw XlsErrors.Xlrd(string.Create(CultureInfo.InvariantCulture, $"STRING/CONTINUE: expected {expected} chars, found {found}"));
            }

            XlsRecord record = records.Read();
            if (record.Code != Continue)
            {
                throw XlsErrors.Xlrd(string.Create(CultureInfo.InvariantCulture, $"Expected CONTINUE record; found record-type 0x{record.Code:X4}"));
            }

            data = record.Data;
            offset = 0;
        }
    }

    /// <summary>A part of a string: in BIFF8 its options byte says how it is encoded.</summary>
    private string ReadStringPart(byte[] data, int offset)
    {
        if (!book.IsUnicode)
        {
            return XlsText.Decode(XlsBytes.Slice(data, offset, data.Length), book.Encoding.Name);
        }

        string encoding = (XlsBytes.At(data, offset) & 1) != 0 ? XlsText.Utf16 : XlsText.Latin1;
        return XlsText.Decode(XlsBytes.Slice(data, offset + 1, data.Length), encoding);
    }

    /// <summary><c>DIMENSIONS</c>: its counts are not trusted, but its size is checked; an empty one is stray bytes.</summary>
    private void ReadDimensions(XlsRecord record)
    {
        if (record.Length == 0)
        {
            return;
        }

        (int start, int size) = book.IsUnicode ? (4, 8) : (2, 6);
        XlsBytes.Fields(record.Data, start, size);
        sheet.Clear();
    }

    private void CheckStandardWidth(XlsRecord record)
    {
        if (record.Length != 2)
        {
            Log($"*** ERROR *** STANDARDWIDTH {record.Length} {PythonBytes.Repr(record.Data)}");
        }

        XlsBytes.UInt16(record.Data, 0);
    }

    private void CheckDefaultRowHeight(XlsRecord record)
    {
        if (record.Length != 4)
        {
            string reading = record.Length == 2 ? "assuming BIFF2 format" : "ignoring this record";
            Log($"*** WARNING: DEFAULTROWHEIGHT record len is {record.Length}, should be 4; {reading}");
        }
    }

    /// <summary><c>SCL</c>: a zoom outside 10% to 400% is reported.</summary>
    private void CheckZoom(byte[] data)
    {
        if (data.Length != 4)
        {
            throw XlsErrors.Struct(4);
        }

        int numerator = XlsBytes.UInt16(data, 0);
        int denominator = XlsBytes.UInt16(data, 2);
        int percent = denominator == 0 ? 0 : (int)(numerator * 100L / denominator);
        if (percent is < 10 or > 400)
        {
            Log($"WARNING *** SCL rcd sheet {number}: should have 0.1 <= num/den <= 4; got {numerator}/{denominator}");
        }
    }

    /// <summary>A stream within the sheet's, such as a chart's, skipped to its <c>EOF</c> record.</summary>
    private void SkipEmbeddedStream(XlsRecord bof)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(bof.Data, 0, 4);
        int version = XlsBytes.UInt16(fields);
        int stream = XlsBytes.UInt16(fields[2..]);
        if (stream != 0x20)
        {
            Log($"*** Unexpected embedded BOF (0x{bof.Code:x4}) at offset {records.Position - bof.Length - 4}: version=0x{version:x4} type=0x{stream:x4}");
        }

        while (records.Read().Code != EndOfFile)
        {
        }
    }

    private void PutNumber(ReadOnlySpan<byte> fields, double value) => Put(fields, new XlsCell(book.NumberType(XlsBytes.UInt16(fields[4..])), value));

    private void PutText(ReadOnlySpan<byte> fields, string text) => Put(fields, new XlsCell(XlsCellType.Text, text));

    /// <summary>Stores the cell of a record that begins with its row and column.</summary>
    private void Put(ReadOnlySpan<byte> fields, XlsCell cell) => sheet.Put(XlsBytes.UInt16(fields), XlsBytes.UInt16(fields[2..]), cell);

    private void Log(FormattableString line) => book.Log.Write(line.ToString(CultureInfo.InvariantCulture) + "\n");
}
