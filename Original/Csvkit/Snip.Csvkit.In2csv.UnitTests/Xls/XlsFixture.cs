using System.Buffers.Binary;
using System.Text;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary>Builds xls workbooks byte by byte: BIFF records, a workbook stream over them, and the OLE2 compound file around it.</summary>
internal static class XlsFixture
{
    /// <summary>The first sheet of <see cref="Book"/> as csvkit writes it.</summary>
    internal const string DataCsv = "name,amount,born,stamp,ok,err\nAlice,1.0,2023-01-01,2023-01-01T18:00:00,True,7\nZo\u00e9,2.5,2023-03-15,2023-03-15T12:00:00,False,42\n";

    /// <summary>The second sheet of <see cref="Book"/> as csvkit writes it.</summary>
    internal const string SecondCsv = "k,v\nx,1.0\ny,0.0\n";

    /// <summary>Gets a BIFF8 workbook of two sheets, <c>Data</c> and <c>Second</c>, in a compound file's short sectors.</summary>
    internal static byte[] Book { get; } = CreateBook();

    /// <summary>Gets a BIFF5 workbook whose code page 1251 text is <c>Привет</c>, in a <c>Book</c> stream.</summary>
    internal static byte[] CyrillicBook { get; } = Biff5("Лист", 1251);

    /// <summary>A record: its type, its length and its data.</summary>
    internal static byte[] Record(int code, params byte[][] fields)
    {
        byte[] data = [.. fields.SelectMany(field => field)];
        return [.. U16(code), .. U16(data.Length), .. data];
    }

    internal static byte[] U16(int value)
    {
        byte[] bytes = new byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
        return bytes;
    }

    internal static byte[] I32(int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }

    internal static byte[] F64(double value)
    {
        byte[] bytes = new byte[8];
        BinaryPrimitives.WriteDoubleLittleEndian(bytes, value);
        return bytes;
    }

    /// <summary>The row, column and cell format a cell record begins with.</summary>
    internal static byte[] At(int row, int column, int format = 0) => [.. U16(row), .. U16(column), .. U16(format)];

    /// <summary>A BIFF8 string after a length field of <paramref name="lengthSize"/> bytes: compressed when it is Latin-1.</summary>
    internal static byte[] Unicode(string text, int lengthSize = 2)
    {
        byte[] length = lengthSize == 1 ? [(byte)text.Length] : U16(text.Length);
        bool isWide = text.Any(character => character > '\u00FF');
        return [.. length, isWide ? (byte)1 : (byte)0, .. isWide ? Encoding.Unicode.GetBytes(text) : Encoding.Latin1.GetBytes(text)];
    }

    internal static byte[] Bof(int stream, int version = 0x0600, int build = 0x0DBB, int year = 1996) =>
        Record(0x0809, U16(version), U16(stream), U16(build), U16(year));

    internal static byte[] Eof() => Record(0x000A);

    internal static byte[] Dimensions(int rows, int columns) => Record(0x0200, I32(0), I32(rows), U16(0), U16(columns), U16(0));

    internal static byte[] Number(int row, int column, double value, int format = 0) => Record(0x0203, At(row, column, format), F64(value));

    internal static byte[] Rk(int row, int column, int raw, int format = 0) => Record(0x027E, At(row, column, format), I32(raw));

    internal static byte[] Label(int row, int column, string text) => Record(0x0204, At(row, column), Unicode(text));

    internal static byte[] SharedLabel(int row, int column, int index) => Record(0x00FD, At(row, column), I32(index));

    internal static byte[] BooleanOrError(int row, int column, byte value, byte isError) => Record(0x0205, At(row, column), [value, isError]);

    /// <summary>A formula and the eight bytes of its saved result.</summary>
    internal static byte[] Formula(int row, int column, byte[] result, int code = 0x0006) => Record(code, At(row, column), result, U16(0), I32(0), U16(0));

    /// <summary>A formula's result that is not a number: its kind and its value.</summary>
    internal static byte[] Special(byte kind, byte value = 0) => [kind, 0, value, 0, 0, 0, 0xFF, 0xFF];

    internal static byte[] Format(int code, string format) => Record(0x041E, U16(code), Unicode(format));

    /// <summary>A BIFF8 cell format showing the number format given.</summary>
    internal static byte[] CellFormat(int format) => Record(0x00E0, U16(0), U16(format), new byte[16]);

    internal static byte[] SharedStrings(params string[] texts) =>
        Record(0x00FC, I32(texts.Length), I32(texts.Length), [.. texts.SelectMany(text => Unicode(text))]);

    /// <summary>A BIFF8 workbook stream: the globals, then each sheet, its position filled in.</summary>
    internal static byte[] Stream(byte[][] globals, params (string Name, byte[][] Records)[] sheets) =>
        Stream(Bof(0x0005), Bof(0x0010), name => Unicode(name, 1), globals, sheets);

    /// <summary>A workbook stream of any version, each sheet's name encoded by <paramref name="encodeName"/>, its length first.</summary>
    internal static byte[] Stream(byte[] globalsBof, byte[] sheetBof, Func<string, byte[]> encodeName, byte[][] globals, params (string Name, byte[][] Records)[] sheets)
    {
        byte[] opening = [.. globalsBof, .. globals.SelectMany(record => record)];
        int position = opening.Length + sheets.Sum(sheet => 10 + encodeName(sheet.Name).Length) + Eof().Length;
        List<byte> boundSheets = [];
        List<byte> bodies = [];
        foreach ((string name, byte[][] records) in sheets)
        {
            boundSheets.AddRange(Record(0x0085, I32(position + bodies.Count), [0, 0], encodeName(name)));
            bodies.AddRange([.. sheetBof, .. records.SelectMany(record => record), .. Eof()]);
        }

        return [.. opening, .. boundSheets, .. Eof(), .. bodies];
    }

    /// <summary>A one-sheet BIFF8 workbook in a compound file, its cell formats General (0) and m/d/yy (1).</summary>
    internal static byte[] OneSheet(params byte[][] records) => OneSheetWithGlobals([CellFormat(0), CellFormat(14)], records);

    /// <summary>A one-sheet BIFF8 workbook in a compound file with the globals given.</summary>
    internal static byte[] OneSheetWithGlobals(byte[][] globals, params byte[][] records) => CompoundFile(Stream(globals, ("Sheet1", records)));

    /// <summary>A BIFF5 workbook with one sheet, whose name and one cell under <c>word</c> are in the code page given, or none when 0.</summary>
    internal static byte[] Biff5(string sheetName, int codePage, params byte[][] records)
    {
        Encoding encoding = CodePagesEncodingProvider.Instance.GetEncoding(1251)!;
        byte[] name = encoding.GetBytes(sheetName);
        byte[] text = encoding.GetBytes("Привет");
        byte[] header = "word"u8.ToArray();
        byte[][] globals = codePage == 0 ? [] : [Record(0x0042, U16(codePage))];
        byte[][] cells =
        [
            Record(0x0204, At(0, 0), U16(header.Length), header),
            Record(0x0204, At(1, 0), U16(text.Length), text),
        ];
        return CompoundFile(
            Stream(Bof(0x0005, 0x0500), Bof(0x0010, 0x0500), _ => [(byte)name.Length, .. name], globals, (sheetName, [.. cells, .. records])),
            "Book");
    }

    /// <summary>
    /// A version 3 compound file holding one stream: sector 0 the allocation table, sector 1 the directory, then a
    /// stream under 4096 bytes in short sectors (sector 2 their table), or a longer one in sectors of its own.
    /// </summary>
    internal static byte[] CompoundFile(byte[] stream, string name = "Workbook")
    {
        bool isShort = stream.Length < 4096;
        int first = isShort ? 3 : 2;
        int sectors = (stream.Length + 511) / 512;
        List<int> table = [-3, -2];
        if (isShort)
        {
            table.Add(-2);
        }

        table.AddRange(Chain(first, sectors));
        byte[] directory =
        [
            .. DirectoryEntry("Root Entry", 5, 1, isShort ? first : -2, isShort ? sectors * 512 : 0),
            .. DirectoryEntry(name, 2, -1, isShort ? 0 : first, stream.Length),
        ];
        List<byte> file = [.. Header(isShort ? 2 : -2, isShort ? 1 : 0), .. Sector(table), .. directory, .. new byte[256]];
        if (isShort)
        {
            file.AddRange(Sector([.. Chain(0, (stream.Length + 63) / 64)]));
        }

        file.AddRange(stream);
        file.AddRange(new byte[(sectors * 512) - stream.Length]);
        return [.. file];
    }

    /// <summary>A directory entry with no siblings.</summary>
    internal static byte[] DirectoryEntry(string name, byte kind, int child, int firstSector, int size, int left = -1, int right = -1)
    {
        byte[] entry = new byte[128];
        Encoding.Unicode.GetBytes(name).CopyTo(entry, 0);
        U16((name.Length + 1) * 2).CopyTo(entry, 64);
        entry[66] = kind;
        I32(left).CopyTo(entry, 68);
        I32(right).CopyTo(entry, 72);
        I32(child).CopyTo(entry, 76);
        I32(firstSector).CopyTo(entry, 116);
        I32(size).CopyTo(entry, 120);
        return entry;
    }

    /// <summary>The 512-byte header: the allocation table in sector 0 and the directory from sector 1.</summary>
    internal static byte[] Header(int shortTableSector, int shortTableSectors)
    {
        byte[] header = new byte[512];
        byte[] signature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
        signature.CopyTo(header, 0);
        U16(0x3E).CopyTo(header, 24);
        U16(3).CopyTo(header, 26);
        header[28] = 0xFE;
        header[29] = 0xFF;
        U16(9).CopyTo(header, 30);
        U16(6).CopyTo(header, 32);
        int[] fields = [1, 1, 0, 4096, shortTableSector, shortTableSectors, -2, 0, 0, .. Enumerable.Repeat(-1, 108)];
        for (int index = 0; index < fields.Length; index++)
        {
            I32(fields[index]).CopyTo(header, 44 + (index * 4));
        }

        return header;
    }

    /// <summary>A sector of 128 table entries, the rest free.</summary>
    internal static byte[] Sector(List<int> entries) => [.. entries.Concat(Enumerable.Repeat(-1, 128 - entries.Count)).SelectMany(I32)];

    /// <summary>A copy of a file with some bytes replaced.</summary>
    internal static byte[] Patch(byte[] file, int position, params byte[] replacement)
    {
        byte[] patched = [.. file];
        replacement.CopyTo(patched, position);
        return patched;
    }

    private static IEnumerable<int> Chain(int first, int count) =>
        Enumerable.Range(first, count).Select(sector => sector == first + count - 1 ? -2 : sector + 1);

    private static byte[] CreateBook()
    {
        byte[][] globals =
        [
            Record(0x0042, U16(1200)),
            Record(0x0022, U16(0)),
            Format(164, "yyyy\\-mm\\-dd\\ hh:mm"),
            CellFormat(0), CellFormat(14), CellFormat(164), CellFormat(2),
            SharedStrings("name", "amount", "born", "stamp", "ok", "err", "Alice", "Zo\u00e9"),
        ];
        byte[][] data =
        [
            Dimensions(3, 6),
            .. Enumerable.Range(0, 6).Select(column => SharedLabel(0, column, column)),
            SharedLabel(1, 0, 6), Rk(1, 1, (1 << 2) | 2, 3), Number(1, 2, 44927, 1), Number(1, 3, 44927.75, 2), BooleanOrError(1, 4, 1, 0), BooleanOrError(1, 5, 7, 1),
            SharedLabel(2, 0, 7), Rk(2, 1, (250 << 2) | 3, 3), Number(2, 2, 45000, 1), Number(2, 3, 45000.5, 2), BooleanOrError(2, 4, 0, 0), BooleanOrError(2, 5, 42, 1),
        ];
        byte[][] second = [Label(0, 0, "k"), Label(0, 1, "v"), Label(1, 0, "x"), Number(1, 1, 1), Label(2, 0, "y"), Number(2, 1, 0)];
        return CompoundFile(Stream(globals, ("Data", data), ("Second", second)));
    }
}
