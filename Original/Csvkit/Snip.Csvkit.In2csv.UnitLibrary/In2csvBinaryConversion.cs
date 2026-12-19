using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.In2csv.Dbf;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv;

/// <summary>
/// in2csv's binary formats (<c>csvkit/utilities/in2csv.py</c>): <c>-n</c> and <c>xlsx</c> through agate-excel's
/// <c>from_xlsx</c> (lines 104-108, 163-166, 177-205), and <c>dbf</c> through agate-dbf's <c>from_dbf</c>
/// (lines 167-170). Standard input is read once and kept (<c>functools.lru_cache</c> on <c>stdin</c>).
/// </summary>
/// <param name="values">The parsed values.</param>
/// <param name="streams">The run's streams.</param>
internal sealed class In2csvBinaryConversion(CommonArguments values, In2csvStreams streams)
{
    private static readonly AgateWarningSite DbfTableLocation = new("agatedbf/table.py", 22, "table = agate.Table(dbf.records, column_names=dbf.field_names)");

    private readonly AgateWarnings warnings = new(streams.Error, CommonArguments.IsTrue(values.GetAttributeOrNone("no_header_row")));
    private byte[]? standardInput;

    private string? InputPath => values.GetAttribute("input_path") as string;

    private bool IsStandardInput => string.IsNullOrEmpty(InputPath) || InputPath == "-";

    /// <summary>Lines 104-108: each sheet's name on its own line.</summary>
    /// <param name="format"><c>xls</c> or <c>xlsx</c>.</param>
    /// <exception cref="PythonException">What openpyxl raises, or <c>NotImplementedError</c> for <c>xls</c>, not ported yet.</exception>
    public void WriteSheetNames(string format)
    {
        RefuseXls(format);
        foreach (string name in XlsxWorkbook.Load(ReadExcelInput(), warnings).SheetNames)
        {
            streams.Output.Write(name + "\n");
        }
    }

    /// <summary>Lines 163-166 and 171: the <c>--sheet</c> sheet (or the active one) as CSV.</summary>
    /// <param name="lineNumbers">Whether <c>-l</c> asks for a line number column.</param>
    /// <exception cref="PythonException">What openpyxl or agate raises.</exception>
    public void WriteXlsx(bool lineNumbers)
    {
        byte[] bytes = ReadExcelInput();
        XlsxReadOptions options = Options();
        XlsxTableReader.Read(XlsxWorkbook.Load(bytes, warnings), values.GetAttribute("sheet") as string, options).WriteCsv(streams.Output, lineNumbers);
    }

    /// <summary>
    /// Lines 167-171: standard input has no file to give dbfread; a file is opened (as <c>hasattr(input_file,
    /// 'name')</c> does), read, and typed by agate's default <c>TypeTester</c>, which no option changes.
    /// </summary>
    /// <param name="lineNumbers">Whether <c>-l</c> asks for a line number column.</param>
    /// <exception cref="PythonException">What dbfread or agate raises.</exception>
    public void WriteDbf(bool lineNumbers)
    {
        string path = IsStandardInput
            ? throw new PythonException("DBFNotFound", "could not find file '<stdin>'")
            : InputPath!;
        Func<string, Stream> openFile = streams.Environment.OpenFile;
        DbfTable table = DbfTable.Read(path, In2csvFiles.ReadAllBytes(path, openFile), memoPath => In2csvFiles.ReadIfPresent(memoPath, openFile));
        IReadOnlyList<AgateDataType> types = CsvkitColumnTypes.Get(new CsvkitTypeArguments(), streams.TimeProvider).PossibleTypes;
        AgateTable.Create(table.Records, [.. table.FieldNames], new AgateTypeTester(types: types), warnings, DbfTableLocation, In2csvValueStr.Cast).WriteCsv(streams.Output, lineNumbers);
    }

    /// <summary>
    /// Lines 177-205 for <c>xlsx</c>: the file read again, every sheet (<c>-</c>) or the listed names and indexes,
    /// each written to <c>&lt;base&gt;_&lt;index or name&gt;.csv</c> beside the input (<c>stdin_…</c> for standard input)
    /// in Python's text mode, its newlines the platform's.
    /// </summary>
    /// <param name="lineNumbers">Whether <c>-l</c> asks for a line number column.</param>
    /// <exception cref="PythonException">What openpyxl or agate raises.</exception>
    public void WriteSheets(bool lineNumbers)
    {
        string writeSheets = values.GetAttribute("write_sheets") as string ?? string.Empty;
        if (writeSheets.Length == 0)
        {
            return;
        }

        XlsxWorkbook book = XlsxWorkbook.Load(ReadExcelInput(), warnings);
        List<(string Title, AgateTable Table)> tables = XlsxTableReader.ReadMany(book, SelectSheets(book, writeSheets), Options());
        string fileBase = IsStandardInput ? "stdin" : In2csvFiles.WithoutExtension(InputPath!);
        bool useSheetNames = CommonArguments.IsTrue(values.GetAttribute("use_sheet_names"));
        for (int index = 0; index < tables.Count; index++)
        {
            WriteFile(FileName(fileBase, useSheetNames ? tables[index].Title : index), tables[index].Table, lineNumbers);
        }
    }

    /// <summary>Lines 188-191: <c>-</c> is every sheet's name; otherwise the comma-separated names and indexes.</summary>
    private static IEnumerable<object> SelectSheets(XlsxWorkbook book, string writeSheets) =>
        writeSheets == "-" ? book.SheetNames : writeSheets.Split(',').Select(SheetSelector);

    /// <summary>Lines 199-202: <c>'%s_%s.csv' % (base, name or index)</c>.</summary>
    private static string FileName(string fileBase, object suffix) => string.Create(CultureInfo.InvariantCulture, $"{fileBase}_{suffix}.csv");

    /// <summary>The <c>NotImplementedError</c> the <c>xls</c> format ends in until its reader is ported (ADR-0127).</summary>
    /// <param name="format">The format.</param>
    /// <exception cref="PythonException"><c>NotImplementedError</c> for <c>xls</c>.</exception>
    public static void RefuseXls(string format)
    {
        if (format == "xls")
        {
            throw new PythonException("NotImplementedError", "snip csv cannot read xls files yet");
        }
    }

    /// <summary>Line 191: an all-digit name is an index.</summary>
    private static object SheetSelector(string sheet) =>
        sheet.Length > 0 && sheet.All(char.IsAsciiDigit) ? (int)BigInteger.Clamp(BigInteger.Parse(sheet, CultureInfo.InvariantCulture), 0, int.MaxValue) : sheet;

    private XlsxReadOptions Options()
    {
        int skipLines = (int)BigInteger.Clamp((BigInteger)values.GetAttribute("skip_lines")!, int.MinValue / 2, int.MaxValue / 2);
        IReadOnlyList<AgateDataType> types = CsvkitColumnTypes.Get(In2csvTool.TypeArguments(values), streams.TimeProvider).PossibleTypes;
        return new XlsxReadOptions(
            skipLines,
            !CommonArguments.IsTrue(values.GetAttribute("no_header_row")),
            CommonArguments.IsTrue(values.GetAttribute("reset_dimensions")),
            types,
            warnings);
    }

    /// <summary>
    /// <c>open_excel_input_file</c>: the file's bytes, or standard input's, read once. Standard input given as a
    /// <see cref="StreamReader"/> is read as its underlying bytes; any other reader's text is taken as UTF-8.
    /// </summary>
    private byte[] ReadExcelInput()
    {
        if (!IsStandardInput)
        {
            return In2csvFiles.ReadAllBytes(InputPath!, streams.Environment.OpenFile);
        }

        return standardInput ??= streams.Input is StreamReader reader ? ReadStream(reader.BaseStream) : Encoding.UTF8.GetBytes(streams.Input.ReadToEnd());
    }

    private static byte[] ReadStream(Stream stream)
    {
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary><c>with open(filename, 'w') as f: table.to_csv(f, ...)</c>: UTF-8, <c>\n</c> written as the platform's newline.</summary>
    private void WriteFile(string fileName, AgateTable table, bool lineNumbers)
    {
        using StringWriter text = new();
        table.WriteCsv(text, lineNumbers);
        byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text.ToString().Replace("\n", Environment.NewLine, StringComparison.Ordinal));
        using Stream file = streams.CreateFile(fileName);
        file.Write(bytes);
    }
}
