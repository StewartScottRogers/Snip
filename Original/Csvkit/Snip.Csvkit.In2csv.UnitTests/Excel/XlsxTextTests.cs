using System.Xml.Linq;
using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>Text.content</c> and <c>read_string_table</c>.</summary>
[TestClass]
public sealed class XlsxTextTests
{
    [TestMethod]
    public void Content_PlainTextAndRuns_AreJoinedWithoutPhonetics()
    {
        XElement item = XElement.Parse("<si><t>a</t><r><t>b</t></r><r><rPr/></r><rPh><t>x</t></rPh></si>");

        Assert.AreEqual("ab", XlsxText.Content(item));
    }

    [TestMethod]
    public void ReadSharedStrings_Table_RemovesX005F()
    {
        XElement table = XElement.Parse("<sst xmlns=\"" + XlsxFixture.MainNamespace + "\"><si><t>a_x005F_x000D_</t></si><si/></sst>");

        CollectionAssert.AreEqual(new[] { "a_x000D_", string.Empty }, XlsxText.ReadSharedStrings(table));
    }
}
