using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>get_rels_path</c> and <c>get_dependents</c> (<c>openpyxl/packaging/relationship.py</c>).</summary>
[TestClass]
public sealed class XlsxRelationshipTests
{
    [TestMethod]
    [DataRow("xl/workbook.xml", "xl/_rels/workbook.xml.rels", DisplayName = "In a folder")]
    [DataRow("workbook.xml", "_rels/workbook.xml.rels", DisplayName = "At the root")]
    public void RelsPath_Part_IsItsRelationshipsPart(string path, string expected)
    {
        Assert.AreEqual(expected, XlsxRelationship.RelsPath(path));
    }

    [TestMethod]
    public void ReadDependents_Targets_AreMadeAbsolute()
    {
        const string Rels = "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"a\" Type=\"t\" Target=\"worksheets/../sheet.xml\"/>"
            + "<Relationship Id=\"b\" Type=\"t\" Target=\"./x/./y.xml\"/>"
            + "<Relationship Id=\"c\" Type=\"t\" Target=\"/root.xml\"/>"
            + "<Relationship Id=\"d\" Type=\"t\" Target=\"http://example.com/\" TargetMode=\"External\"/>"
            + "<Relationship/></Relationships>";
        XlsxArchive archive = XlsxArchive.Open(XlsxFixture.Zip(new Dictionary<string, string> { ["xl/_rels/workbook.xml.rels"] = Rels, ["_rels/top.rels"] = Rels.Replace("worksheets/../sheet.xml", "../../up.xml", StringComparison.Ordinal).Replace("./x/./y.xml", ".", StringComparison.Ordinal) }));

        Dictionary<string, XlsxRelationship> nested = XlsxRelationship.ReadDependents(archive, "xl/_rels/workbook.xml.rels");
        Dictionary<string, XlsxRelationship> top = XlsxRelationship.ReadDependents(archive, "_rels/top.rels");

        Assert.AreEqual("xl/sheet.xml", nested["a"].Target);
        Assert.AreEqual("xl/x/y.xml", nested["b"].Target);
        Assert.AreEqual("root.xml", nested["c"].Target);
        Assert.AreEqual("http://example.com/", nested["d"].Target);
        Assert.AreEqual(string.Empty, nested[string.Empty].Type);
        Assert.AreEqual("../../up.xml", top["a"].Target);
        Assert.AreEqual(".", top["b"].Target);
    }
}
