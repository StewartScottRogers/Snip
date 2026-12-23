using System.Globalization;
using System.IO.Compression;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// An xls workbook of Excel 5.0 to 2003 (BIFF5 to BIFF8), as xlrd 2.0.2's <c>open_workbook</c> opens it: the workbook
/// stream found, its globals read (<c>Book.parse_globals</c>), and each sheet read when it is asked for. Older
/// workbooks, whose sheets are laid out differently, are not ported yet.
/// </summary>
internal sealed class XlsWorkbook
{
    private const int EndOfFile = 0x000A;
    private const int Continue = 0x003C;
    private const int FirstPortedVersion = 50;
    private const int FirstUnicodeVersion = 80;

    private static readonly byte[] ZipSignature = [(byte)'P', (byte)'K', 3, 4];

    /// <summary><c>inspect_format</c>'s parts that tell a zip package's kind, in the order it looks for them.</summary>
    private static readonly (string Part, string Kind)[] PackageKinds =
    [
        ("xl/workbook.xml", "Excel xlsx file"),
        ("xl/workbook.bin", "Excel 2007 xlsb file"),
        ("content.xml", "Openoffice.org ODS file"),
    ];

    private static readonly Dictionary<int, Action<XlsWorkbook, byte[]>> Handlers = new()
    {
        [0x00FC] = static (book, data) => book.ReadSharedStrings(data),
        [0x041E] = static (book, data) => book.ReadFormat(data),
        [0x00E0] = static (book, data) => book.ReadExtendedFormat(data),
        [0x0085] = static (book, data) => book.ReadBoundSheet(data),
        [0x0022] = static (book, data) => book.ReadDateMode(data),
        [0x0042] = static (book, data) => book.Encoding.SetCodePage(XlsBytes.UInt16(data, 0)),
        [0x008C] = static (book, data) => book.SetCountry(data),
        [0x0017] = static (book, data) => book.ReadExternalSheets(data),
        [0x0018] = static (book, _) => book.Encoding.Derive(),
        [0x002F] = static (_, _) => throw XlsErrors.Xlrd("Workbook is encrypted"),
    };

    private readonly XlsRecordReader records;
    private readonly Dictionary<int, bool> formats = [];
    private readonly List<int> cellFormats = [];
    private readonly Dictionary<int, XlsCellType> numberTypes = new() { [0] = XlsCellType.Number };
    private readonly List<string> sheetNames = [];
    private readonly List<long> sheetPositions = [];
    private readonly Dictionary<string, int> sheetNumbers = new(StringComparer.Ordinal);
    private readonly Dictionary<int, XlsSheet> sheets = [];
    private (int User, int System) countries;

    private XlsWorkbook(byte[] bytes, string? encodingOverride, TextWriter log, XlsLimits limits)
    {
        Log = log;
        (byte[] stream, int start) = FindWorkbookStream(bytes, log);
        records = new XlsRecordReader(stream, start, limits);
        int version = records.ReadGlobalsBof();
        if (version == 0)
        {
            throw XlsErrors.Xlrd("Can't determine file's BIFF version");
        }

        if (version < FirstPortedVersion)
        {
            throw new PythonException("NotImplementedError", "snip csv cannot read xls files from before Excel 5.0 yet");
        }

        IsUnicode = version >= FirstUnicodeVersion;
        Encoding = new XlsEncoding(IsUnicode, encodingOverride, log);
        ReadGlobals();
    }

    /// <summary>Gets where xlrd's warnings go: standard output, before the CSV.</summary>
    public TextWriter Log { get; }

    /// <summary>Gets whether the workbook is BIFF8, whose strings are Unicode.</summary>
    public bool IsUnicode { get; }

    /// <summary>Gets the codec of the byte strings before BIFF8.</summary>
    public XlsEncoding Encoding { get; }

    /// <summary>Gets the shared strings.</summary>
    public IReadOnlyList<string> SharedStrings { get; private set; } = [];

    /// <summary>Gets the worksheets' names, in order.</summary>
    public IReadOnlyList<string> SheetNames => sheetNames;

    /// <summary>Gets whether dates count from 1904 instead of 1900 (<c>datemode</c>).</summary>
    public bool DatesFrom1904 { get; private set; }

    /// <summary><c>xlrd.open_workbook(file_contents=..., on_demand=True)</c>: no sheet is read yet.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="encodingOverride">The <c>--encoding-xls</c> value, or <see langword="null"/>.</param>
    /// <param name="log">Where xlrd's warnings go: standard output.</param>
    /// <param name="limits">The bounds on the work a file may cause.</param>
    /// <returns>The workbook.</returns>
    /// <exception cref="PythonException">What xlrd or CPython raises, or <c>NotImplementedError</c> before Excel 5.0.</exception>
    public static XlsWorkbook Open(byte[] bytes, string? encodingOverride, TextWriter log, XlsLimits limits)
    {
        RefuseOtherFormats(bytes);
        return new XlsWorkbook(bytes, encodingOverride, log, limits);
    }

    /// <summary>
    /// in2csv's <c>sheet_names</c>: <c>xlrd.open_workbook(file_contents=...)</c>, which reads every sheet, so that a
    /// damaged one ends the run, and then only their names are kept.
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="log">Where xlrd's warnings go: standard output.</param>
    /// <param name="limits">The bounds on the work a file may cause.</param>
    /// <returns>The names, in order.</returns>
    /// <exception cref="PythonException">What <see cref="Open"/> or reading a sheet raises.</exception>
    public static IReadOnlyList<string> ReadSheetNames(byte[] bytes, TextWriter log, XlsLimits limits)
    {
        XlsWorkbook book = Open(bytes, null, log, limits);
        for (int number = 0; number < book.sheetNames.Count; number++)
        {
            book.ReadSheet(number);
        }

        return book.sheetNames;
    }

    /// <summary><c>sheet_by_name</c>: the first sheet of that name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="PythonException"><c>XLRDError</c> when there is none.</exception>
    public XlsSheet ByName(string name) => sheetNumbers.TryGetValue(name, out int number)
        ? ByIndex(number)
        : throw XlsErrors.Xlrd($"No sheet named <{PythonStrings.Repr(name)}>");

    /// <summary><c>sheet_by_index</c>: the sheet, read the first time it is asked for.</summary>
    /// <param name="index">The index, from 0.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> when there are no more than <paramref name="index"/> sheets.</exception>
    public XlsSheet ByIndex(int index)
    {
        if (index >= sheetNames.Count)
        {
            throw XlsErrors.Index("list");
        }

        if (!sheets.TryGetValue(index, out XlsSheet? sheet))
        {
            sheet = ReadSheet(index);
            sheets[index] = sheet;
        }

        return sheet;
    }

    /// <summary>The type of a number in the cell format given: a date or a number (<c>_xf_index_to_xl_type_map</c>).</summary>
    /// <param name="cellFormat">The cell's <c>XF</c> index.</param>
    /// <returns>The type.</returns>
    /// <exception cref="PythonException"><c>KeyError</c> for an index the workbook does not define.</exception>
    public XlsCellType NumberType(int cellFormat) => numberTypes.TryGetValue(cellFormat, out XlsCellType type)
        ? type
        : throw new PythonException("KeyError", cellFormat.ToString(CultureInfo.InvariantCulture));

    /// <summary>A <c>COUNTRY</c> record, which must agree with any before it.</summary>
    /// <param name="data">The record's data.</param>
    /// <exception cref="PythonException"><c>AssertionError</c> when it does not.</exception>
    public void SetCountry(byte[] data)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, 4);
        (int User, int System) read = (XlsBytes.UInt16(fields), XlsBytes.UInt16(fields[2..]));
        if (countries != (0, 0) && countries != read)
        {
            throw XlsErrors.Assertion();
        }

        countries = read;
    }

    /// <summary><c>inspect_format</c> (<c>xlrd/__init__.py</c>): a zip package is refused by what it holds; empty content is taken for no path.</summary>
    private static void RefuseOtherFormats(byte[] bytes)
    {
        if (bytes.Length == 0)
        {
            throw new PythonException("TypeError", "expected str, bytes or os.PathLike object, not NoneType");
        }

        if (bytes.AsSpan().StartsWith(ZipSignature))
        {
            throw XlsErrors.Xlrd(PackageKind(bytes) + "; not supported");
        }
    }

    private static string PackageKind(byte[] bytes)
    {
        try
        {
            using ZipArchive zip = new(new MemoryStream(bytes), ZipArchiveMode.Read);
            HashSet<string> parts = [.. zip.Entries.Select(entry => entry.FullName.Replace('\\', '/').ToLowerInvariant())];
            return PackageKinds.Where(kind => parts.Contains(kind.Part)).Select(kind => kind.Kind).FirstOrDefault("Unknown ZIP file");
        }
        catch (InvalidDataException)
        {
            throw new PythonException("zipfile.BadZipFile", "File is not a zip file");
        }
    }

    /// <summary><c>biff2_8_load</c> (<c>book.py</c> lines 634-650): the <c>Workbook</c> or <c>Book</c> stream of a compound file, or the bare records.</summary>
    private static (byte[] Bytes, int Start) FindWorkbookStream(byte[] bytes, TextWriter log) =>
        bytes.AsSpan().StartsWith(XlsCompoundFile.Signature) ? FindWorkbookStream(new XlsCompoundFile(bytes, log)) : (bytes, 0);

    private static (byte[] Bytes, int Start) FindWorkbookStream(XlsCompoundFile file)
    {
        foreach (string name in (string[])["Workbook", "Book"])
        {
            if (file.Locate(name) is (byte[] { Length: > 0 } stream, int start))
            {
                return (stream, start);
            }
        }

        throw XlsErrors.Xlrd("Can't find workbook in OLE2 compound document");
    }

    private void ReadGlobals()
    {
        for (XlsRecord record = records.Read(); record.Code != EndOfFile; record = records.Read())
        {
            if (Handlers.TryGetValue(record.Code, out Action<XlsWorkbook, byte[]>? handle))
            {
                handle(this, record.Data);
            }
        }

        for (int index = 0; index < cellFormats.Count; index++)
        {
            numberTypes[index] = TypeOf(cellFormats[index]);
        }

        _ = Encoding.Name;
    }

    private void ReadSharedStrings(byte[] data)
    {
        List<byte[]> parts = [data];
        while (records.ReadIf(Continue) is byte[] part)
        {
            parts.Add(part);
        }

        SharedStrings = XlsSharedStrings.Read(parts);
    }

    /// <summary><c>handle_format</c>: a number format's code and whether its string shows a date.</summary>
    private void ReadFormat(byte[] data)
    {
        _ = Encoding.Name;
        int code = XlsBytes.UInt16(data, 0);
        string format = IsUnicode ? XlsText.UnpackUnicode(data, 2, 2) : XlsText.UnpackString(data, 2, Encoding.Name, 1).Text;
        formats[code] = XlsNumberFormats.IsDate(format);
    }

    /// <summary><c>handle_xf</c>: a cell format's number format, an undefined one read as 0, General.</summary>
    private void ReadExtendedFormat(byte[] data)
    {
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, IsUnicode ? 20 : 16);
        if (cellFormats.Count == 0)
        {
            foreach ((int code, bool isDate) in XlsNumberFormats.Standard)
            {
                formats.TryAdd(code, isDate);
            }
        }

        int format = XlsBytes.UInt16(fields[2..]);
        cellFormats.Add(formats.ContainsKey(format) ? format : 0);
    }

    private XlsCellType TypeOf(int format) => formats[format] ? XlsCellType.Date : XlsCellType.Number;

    /// <summary><c>handle_boundsheet</c>: a worksheet's name and position; charts, macro sheets and modules are left out.</summary>
    private void ReadBoundSheet(byte[] data)
    {
        Encoding.Derive();
        ReadOnlySpan<byte> fields = XlsBytes.Fields(data, 0, 6);
        long position = (long)XlsBytes.Int32(fields) + records.Start;
        bool isWorksheet = fields[5] == 0;
        string name = IsUnicode ? XlsText.UnpackUnicode(data, 6, 1) : XlsText.UnpackString(data, 6, Encoding.Name, 1).Text;
        if (isWorksheet)
        {
            sheetNumbers.TryAdd(name, sheetNames.Count);
            sheetNames.Add(name);
            sheetPositions.Add(position);
        }
    }

    private void ReadDateMode(byte[] data) => DatesFrom1904 = XlsBytes.UInt16(data, 0) switch
    {
        0 => false,
        1 => true,
        _ => throw XlsErrors.Assertion(),
    };

    /// <summary><c>handle_externsheet</c>: read only for the records it runs over and the codec it derives.</summary>
    private void ReadExternalSheets(byte[] data)
    {
        Encoding.Derive();
        if (!IsUnicode)
        {
            return;
        }

        int missing = (XlsBytes.UInt16(data, 0) * 6) + 2 - data.Length;
        while (missing > 0)
        {
            XlsRecord record = records.Read();
            missing -= record.Code == Continue ? record.Data.Length : throw XlsErrors.Xlrd("Missing CONTINUE after EXTERNSHEET record");
        }
    }

    private XlsSheet ReadSheet(int number)
    {
        records.Position = sheetPositions[number];
        records.ReadWorksheetBof();
        return XlsSheetReader.Read(this, records, number);
    }
}
