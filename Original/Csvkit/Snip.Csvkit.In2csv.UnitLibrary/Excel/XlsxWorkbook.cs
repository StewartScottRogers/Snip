using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>load_workbook(f, read_only=True, data_only=True)</c> (<c>openpyxl/reader/excel.py</c>): the
/// package's content types, the shared strings, the workbook part (its sheets, active sheet and epoch), the styles,
/// then each sheet through the workbook's relationships.
/// </summary>
internal sealed class XlsxWorkbook
{
    private const string SharedStringsType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml";

    /// <summary><c>XLTM</c>, <c>XLTX</c>, <c>XLSM</c> and <c>XLSX</c>, in the order <c>_find_workbook_part</c> tries them.</summary>
    private static readonly string[] WorkbookTypes =
    [
        "application/vnd.ms-excel.template.macroEnabled.main+xml",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.template.main+xml",
        "application/vnd.ms-excel.sheet.macroEnabled.main+xml",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml",
    ];

    private static readonly AgateWarningSite InvalidSheet = new("openpyxl/reader/workbook.py", 84, "warn(msg)");

    private static readonly HashSet<string> FalseValues = [string.Empty, "false", "f", "0"];

    private readonly int activeIndex;

    private XlsxWorkbook(IReadOnlyList<XlsxSheet> sheets, int activeIndex)
    {
        Sheets = sheets;
        this.activeIndex = activeIndex;
    }

    /// <summary>Gets the sheets, chartsheets included.</summary>
    public IReadOnlyList<XlsxSheet> Sheets { get; }

    /// <summary>Gets the sheets' names (<c>sheetnames</c>).</summary>
    public IReadOnlyList<string> SheetNames => [.. Sheets.Select(sheet => sheet.Title)];

    /// <summary>Gets the active sheet (<c>active</c>): the first book view's <c>activeTab</c>, or <see langword="null"/> when out of range.</summary>
    public XlsxSheet? Active => activeIndex >= 0 && activeIndex < Sheets.Count ? Sheets[activeIndex] : null;

    /// <summary><c>load_workbook</c>.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="warnings">Where Python's warnings go.</param>
    /// <returns>The workbook.</returns>
    /// <exception cref="PythonException">What <c>zipfile</c>, ElementTree or openpyxl raises for a file that is not a workbook.</exception>
    public static XlsxWorkbook Load(byte[] bytes, AgateWarnings warnings)
    {
        XlsxArchive archive = XlsxArchive.Open(bytes);
        XElement manifest = XlsxXml.Parse(archive.Read("[Content_Types].xml"));
        List<string> sharedStrings = ReadSharedStrings(archive, manifest);
        string workbookPart = FindWorkbookPart(manifest);
        XElement workbook = XlsxXml.Parse(archive.Read(workbookPart));
        XlsxStyles styles = ReadStyles(archive, warnings);
        DateTime epoch = IsDate1904(workbook) ? OpenpyxlDates.MacEpoch : OpenpyxlDates.WindowsEpoch;
        XlsxSheetFactory factory = new(archive, () => new XlsxCellReader(sharedStrings, styles, epoch, warnings), styles);
        return new XlsxWorkbook(ReadSheets(archive, workbook, workbookPart, factory, warnings), ActiveTab(workbook));
    }
    /// <summary><c>book[name]</c>: the first sheet with the name.</summary>
    /// <param name="title">The name.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="PythonException"><c>KeyError</c> when no sheet has it.</exception>
    public XlsxSheet ByName(string title) =>
        Sheets.FirstOrDefault(sheet => sheet.Title == title)
        ?? throw new PythonException("KeyError", PythonStrings.Repr($"Worksheet {title} does not exist."));

    /// <summary><c>book.worksheets[index]</c>: the worksheets, chartsheets left out.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> when there are not that many worksheets.</exception>
    public XlsxSheet ByIndex(int index)
    {
        List<XlsxSheet> worksheets = [.. Sheets.Where(sheet => sheet.Worksheet is not null)];
        return index < worksheets.Count ? worksheets[index] : throw new PythonException("IndexError", "list index out of range");
    }

    private static List<string> ReadSharedStrings(XlsxArchive archive, XElement manifest)
    {
        string? stringsPart = FindOverride(manifest, SharedStringsType);
        return stringsPart is null ? [] : XlsxText.ReadSharedStrings(XlsxXml.Parse(archive.Read(stringsPart)));
    }

    private static XlsxStyles ReadStyles(XlsxArchive archive, AgateWarnings warnings) =>
        archive.Contains("xl/styles.xml") ? XlsxStyles.Read(XlsxXml.Parse(archive.Read("xl/styles.xml")), warnings) : XlsxStyles.Default;

    /// <summary><c>read_sheets</c> and <c>read_worksheets</c>: a sheet without an id is warned about and left out.</summary>
    private static List<XlsxSheet> ReadSheets(XlsxArchive archive, XElement workbook, string workbookPart, XlsxSheetFactory factory, AgateWarnings warnings)
    {
        List<XlsxSheet> sheets = [];
        Dictionary<string, XlsxRelationship>? relationships = null;
        foreach (XElement sheet in XlsxXml.Grandchildren(workbook, "sheets", "sheet"))
        {
            string id = SheetId(sheet);
            if (id.Length == 0)
            {
                warnings.Warn(InvalidSheet, "UserWarning", "File contains an invalid specification for 0. This will be removed");
                continue;
            }

            relationships ??= XlsxRelationship.ReadDependents(archive, XlsxRelationship.RelsPath(workbookPart));
            factory.Add(sheets, (string?)sheet.Attribute("name") ?? string.Empty, Relationship(relationships, id));
        }

        return sheets;
    }


    private static string SheetId(XElement sheet) =>
        sheet.Attributes().Where(attribute => attribute.Name.LocalName == "id").Select(attribute => attribute.Value).FirstOrDefault(string.Empty);

    private static XlsxRelationship Relationship(Dictionary<string, XlsxRelationship> relationships, string id) =>
        relationships.TryGetValue(id, out XlsxRelationship? found) ? found : throw new PythonException("KeyError", PythonStrings.Repr(id));

    private static string? FindOverride(XElement manifest, string contentType) =>
        XlsxXml.Children(manifest, "Override")
            .Where(part => (string?)part.Attribute("ContentType") == contentType)
            .Select(part => ((string?)part.Attribute("PartName") ?? string.Empty).TrimStart('/'))
            .FirstOrDefault();

    /// <summary><c>_find_workbook_part</c>: an override of a workbook type, else <c>xl/workbook.xml</c> when a default names one.</summary>
    private static string FindWorkbookPart(XElement manifest)
    {
        string? part = WorkbookTypes.Select(type => FindOverride(manifest, type)).FirstOrDefault(found => found is not null);
        if (part is not null)
        {
            return part;
        }

        bool defaultIsWorkbook = XlsxXml.Children(manifest, "Default").Any(type => WorkbookTypes.Contains((string?)type.Attribute("ContentType")));
        return defaultIsWorkbook ? "xl/workbook.xml" : throw new PythonException("OSError", "File contains no valid workbook part");
    }

    /// <summary><c>workbookPr</c>'s <c>date1904</c>, a <c>Bool</c> descriptor: anything but <c>false</c>, <c>f</c>, <c>0</c> and empty is true.</summary>
    private static bool IsDate1904(XElement workbook)
    {
        XAttribute? value = XlsxXml.Children(workbook, "workbookPr").Select(Date1904Attribute).FirstOrDefault();
        return value is not null && !FalseValues.Contains(value.Value);
    }

    private static XAttribute? Date1904Attribute(XElement properties) => properties.Attribute("date1904");

    /// <summary><c>WorkbookPackage.active</c>: the first book view's <c>activeTab</c> (0 when it has none), or 0 without views.</summary>
    private static int ActiveTab(XElement workbook)
    {
        XElement? view = XlsxXml.Grandchildren(workbook, "bookViews", "workbookView").FirstOrDefault();
        return view is null ? 0 : XlsxXml.IntegerAttribute(view, "activeTab", 0);
    }

    /// <summary><c>read_worksheets</c> for one sheet: a missing part is passed over, a chartsheet kept by name.</summary>
    /// <param name="archive">The package.</param>
    /// <param name="createCellReader">Creates a parser for a worksheet's rows.</param>
    /// <param name="styles">The workbook's styles.</param>
    private sealed class XlsxSheetFactory(XlsxArchive archive, Func<XlsxCellReader> createCellReader, XlsxStyles styles)
    {
        public void Add(List<XlsxSheet> sheets, string title, XlsxRelationship relationship)
        {
            if (!archive.Contains(relationship.Target))
            {
                return;
            }

            if (relationship.Type.Contains("chartsheet", StringComparison.Ordinal))
            {
                AddChartsheet(sheets, title, relationship);
                return;
            }

            sheets.Add(new XlsxSheet(title, new XlsxWorksheet(title, XlsxXml.Parse(archive.Read(relationship.Target)), createCellReader, styles)));
        }

        /// <summary><c>read_chartsheet</c>: without a relationships part, <c>rels</c> stays a list and <c>rels.find</c> fails.</summary>
        private void AddChartsheet(List<XlsxSheet> sheets, string title, XlsxRelationship relationship)
        {
            _ = XlsxXml.Parse(archive.Read(relationship.Target));
            if (!archive.Contains(XlsxRelationship.RelsPath(relationship.Target)))
            {
                throw new PythonException("AttributeError", "'list' object has no attribute 'find'");
            }

            sheets.Add(new XlsxSheet(title, null));
        }
    }
}
