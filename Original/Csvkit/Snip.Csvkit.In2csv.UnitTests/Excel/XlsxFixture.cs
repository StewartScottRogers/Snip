using System.IO.Compression;
using System.Text;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>Builds xlsx packages by hand: a zip of XML parts, and the two-sheet workbook the in2csv tests convert.</summary>
internal static class XlsxFixture
{
    internal const string MainNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    internal const string WorksheetType = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet";
    internal const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
    internal const string SharedStringsContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml";

    /// <summary>A stylesheet whose styles 1, 2 and 3 are a date, a custom date and time, and a time; 4 is a duration.</summary>
    internal const string Styles =
        "<styleSheet xmlns=\"" + MainNamespace + "\"><numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"yyyy-mm-dd hh:mm\"/></numFmts>"
        + "<fonts count=\"1\"><font/></fonts><fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills><borders count=\"1\"><border/></borders>"
        + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\"/></cellStyleXfs>"
        + "<cellXfs count=\"5\"><xf numFmtId=\"0\"/><xf numFmtId=\"14\"/><xf numFmtId=\"164\"/><xf numFmtId=\"21\"/><xf numFmtId=\"46\"/></cellXfs>"
        + "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>";

    /// <summary>
    /// Sheet "Data": a header of shared strings, then text, an int and a float, dates in style 1, datetimes in
    /// style 2, times in style 3 and bools.
    /// </summary>
    internal static readonly string DataSheet = Sheet(
        "A1:F3",
        "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"s\"><v>1</v></c><c r=\"C1\" t=\"s\"><v>2</v></c><c r=\"D1\" t=\"s\"><v>3</v></c><c r=\"E1\" t=\"s\"><v>4</v></c><c r=\"F1\" t=\"s\"><v>5</v></c></row>"
        + "<row r=\"2\"><c r=\"A2\" t=\"s\"><v>6</v></c><c r=\"B2\"><v>1</v></c><c r=\"C2\" s=\"1\"><v>44927</v></c><c r=\"D2\" s=\"2\"><v>44927.75</v></c><c r=\"E2\" s=\"3\"><v>0.5</v></c><c r=\"F2\" t=\"b\"><v>1</v></c></row>"
        + "<row r=\"3\"><c r=\"A3\" t=\"s\"><v>7</v></c><c r=\"B3\"><v>2.5</v></c><c r=\"C3\" s=\"1\"><v>45000</v></c><c r=\"D3\" s=\"2\"><v>45000.5</v></c><c r=\"E3\" s=\"3\"><v>0.75</v></c><c r=\"F3\" t=\"b\"><v>0</v></c></row>");

    /// <summary>Sheet "Second": dimensions of a single cell (so agate-excel recalculates them), a str, inline strings, an exponent and an error.</summary>
    internal static readonly string SecondSheet = Sheet(
        "A1",
        "<row r=\"1\"><c r=\"A1\" t=\"str\"><v>id</v></c><c r=\"B1\" t=\"inlineStr\"><is><t>label</t></is></c></row>"
        + "<row r=\"2\"><c r=\"A2\"><f>1+2</f><v>3</v></c><c r=\"B2\" t=\"inlineStr\"><is><r><t>x</t></r><r><t>y</t></r></is></c></row>"
        + "<row r=\"3\"><c r=\"A3\"><v>1E3</v></c><c r=\"B3\" t=\"e\"><v>#N/A</v></c></row>");

    /// <summary>The CSV of sheet "Data".</summary>
    internal const string DataCsv = "name,amount,born,stamp,at,ok\nAlice,1,2023-01-01,2023-01-01T18:00:00,12:00:00,True\nBob,2.5,2023-03-15,2023-03-15T12:00:00,18:00:00,False\n";

    /// <summary>The CSV of sheet "Second".</summary>
    internal const string SecondCsv = "id,label\n3,xy\n1000.0,#N/A\n";

    /// <summary>Gets the workbook in2csv's tests convert: "Data" (active) and "Second".</summary>
    internal static byte[] Book { get; } = Zip(Package(
        "<sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/><sheet name=\"Second\" sheetId=\"2\" r:id=\"rId2\"/>",
        ("rId1", "worksheets/sheet1.xml", DataSheet),
        ("rId2", "/xl/worksheets/sheet2.xml", SecondSheet)));

    /// <summary>A worksheet part with a dimension (none when <see langword="null"/>) and rows.</summary>
    internal static string Sheet(string? dimension, string rows) =>
        "<worksheet xmlns=\"" + MainNamespace + "\">" + (dimension is null ? string.Empty : $"<dimension ref=\"{dimension}\"/>") + "<sheetData>" + rows + "</sheetData></worksheet>";

    /// <summary>
    /// A package's parts: content types, the shared strings, the workbook with <paramref name="sheetElements"/> and
    /// optional extra workbook XML, its relationships, the styles, and each sheet at <c>xl/</c> plus its target.
    /// </summary>
    internal static Dictionary<string, string> Package(string sheetElements, params (string Id, string Target, string Xml)[] sheets) =>
        Package(sheetElements, "<bookViews><workbookView activeTab=\"0\"/></bookViews>", sheets);

    /// <summary>As <see cref="Package(string, ValueTuple{string, string, string}[])"/>, with the workbook's XML before its sheets given.</summary>
    internal static Dictionary<string, string> Package(string sheetElements, string workbookHead, params (string Id, string Target, string Xml)[] sheets)
    {
        Dictionary<string, string> parts = new(StringComparer.Ordinal)
        {
            ["[Content_Types].xml"] = "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
                + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
                + $"<Override PartName=\"/xl/workbook.xml\" ContentType=\"{WorkbookContentType}\"/>"
                + $"<Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"{SharedStringsContentType}\"/></Types>",
            ["xl/sharedStrings.xml"] = "<sst xmlns=\"" + MainNamespace + "\">"
                + "<si><t>name</t></si><si><t>amount</t></si><si><t>born</t></si><si><t>stamp</t></si><si><t>at</t></si><si><t>ok</t></si>"
                + "<si><t>Alice</t></si><si><r><t>Bo</t></r><r><t>b</t></r><rPh sb=\"0\" eb=\"1\"><t>x</t></rPh></si></sst>",
            ["xl/workbook.xml"] = "<workbook xmlns=\"" + MainNamespace + "\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">"
                + workbookHead + "<sheets>" + sheetElements + "</sheets></workbook>",
            ["xl/_rels/workbook.xml.rels"] = "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + string.Concat(sheets.Select(sheet => $"<Relationship Id=\"{sheet.Id}\" Type=\"{WorksheetType}\" Target=\"{sheet.Target}\"/>"))
                + "</Relationships>",
            ["xl/styles.xml"] = Styles,
        };
        foreach ((string _, string target, string xml) in sheets)
        {
            parts[target.StartsWith('/') ? target[1..] : "xl/" + target] = xml;
        }

        return parts;
    }

    /// <summary>A zip of the parts, each in UTF-8.</summary>
    internal static byte[] Zip(IReadOnlyDictionary<string, string> parts)
    {
        using MemoryStream buffer = new();
        using (ZipArchive zip = new(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string name, string text) in parts)
            {
                using Stream entry = zip.CreateEntry(name).Open();
                entry.Write(Encoding.UTF8.GetBytes(text));
            }
        }

        return buffer.ToArray();
    }

    /// <summary>The workbook with one part replaced (or removed when <paramref name="text"/> is <see langword="null"/>).</summary>
    internal static byte[] With(Dictionary<string, string> parts, string name, string? text)
    {
        Dictionary<string, string> changed = new(parts, StringComparer.Ordinal);
        if (text is null)
        {
            changed.Remove(name);
        }
        else
        {
            changed[name] = text;
        }

        return Zip(changed);
    }
}
