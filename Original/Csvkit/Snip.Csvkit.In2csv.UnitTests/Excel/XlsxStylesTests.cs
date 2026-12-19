using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>apply_stylesheet</c> and <c>_normalise_numbers</c> (<c>openpyxl/styles/stylesheet.py</c> lines 165-240).</summary>
[TestClass]
public sealed class XlsxStylesTests
{
    private const string Head = "<styleSheet xmlns=\"" + XlsxFixture.MainNamespace + "\">";
    private const string NamedStyles = "<cellStyles><cellStyle name=\"Normal\" xfId=\"0\"/></cellStyles>";

    private static (XlsxStyles Styles, string Warnings) Read(string body)
    {
        using StringWriter error = new();
        XlsxStyles styles = XlsxStyles.Read(XElement.Parse(Head + body + "</styleSheet>"), new AgateWarnings(error, false));
        return (styles, error.ToString());
    }

    [TestMethod]
    public void Read_Stylesheet_IndexesDatesAndDurations()
    {
        (XlsxStyles styles, string warnings) = Read(XlsxFixture.Styles[(Head.Length)..^"</styleSheet>".Length]);

        Assert.AreEqual(string.Empty, warnings);
        Assert.IsFalse(styles.IsDate(0));
        Assert.IsTrue(styles.IsDate(1));
        Assert.IsTrue(styles.IsDate(2));
        Assert.IsTrue(styles.IsDate(4));
        Assert.IsTrue(styles.IsTimeDelta(4));
        Assert.IsFalse(styles.IsTimeDelta(3));
        Assert.AreEqual("mm-dd-yy", styles.NumberFormat(1));
        Assert.AreEqual("yyyy-mm-dd hh:mm", styles.NumberFormat(2));
    }

    [TestMethod]
    public void Read_CustomFormats_AreRebasedFrom164AndBuiltinsReused()
    {
        (XlsxStyles styles, _) = Read(
            "<numFmts><numFmt numFmtId=\"170\" formatCode=\"0.00\"/><numFmt numFmtId=\"171\" formatCode=\"#\"/><numFmt numFmtId=\"172\" formatCode=\"#\"/><numFmt numFmtId=\"173\"/></numFmts>"
            + "<cellXfs><xf numFmtId=\"170\"/><xf numFmtId=\"171\"/><xf numFmtId=\"172\"/><xf numFmtId=\"30\"/><xf/></cellXfs>" + NamedStyles);

        Assert.AreEqual("0.00", styles.NumberFormat(0));
        Assert.AreEqual("#", styles.NumberFormat(1));
        Assert.AreEqual("#", styles.NumberFormat(2));
        Assert.AreEqual("General", styles.NumberFormat(3));
        Assert.AreEqual("General", styles.NumberFormat(4));
    }

    [TestMethod]
    public void Read_NoCellStyles_WarnsAndUsesTheDefaults()
    {
        (XlsxStyles styles, string warnings) = Read(NamedStyles);

        Assert.AreEqual("openpyxl/styles/stylesheet.py:232: UserWarning: Workbook contains no stylesheet, using openpyxl's defaults\n  warn(\"Workbook contains no stylesheet, using openpyxl's defaults\")\n", warnings);
        Assert.AreEqual("General", styles.NumberFormat(0));
    }

    [TestMethod]
    public void Read_NoNamedStyle_Warns()
    {
        (_, string warnings) = Read("<cellXfs><xf numFmtId=\"0\"/></cellXfs>");

        Assert.AreEqual("openpyxl/styles/stylesheet.py:237: UserWarning: Workbook contains no default style, apply openpyxl's default\n  warn(\"Workbook contains no default style, apply openpyxl's default\")\n", warnings);
    }

    [TestMethod]
    [DataRow(1, DisplayName = "Past the styles")]
    [DataRow(-1, DisplayName = "Negative")]
    public void NumberFormat_UnknownStyle_RaisesIndexError(int styleId)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => XlsxStyles.Default.NumberFormat(styleId));

        Assert.AreEqual("IndexError", error.TypeName);
    }
}
