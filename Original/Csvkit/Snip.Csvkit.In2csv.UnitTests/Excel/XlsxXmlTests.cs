using System.Text;
using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>How openpyxl's parts are parsed: ElementTree's whitespace, local names and <c>int()</c> attributes.</summary>
[TestClass]
public sealed class XlsxXmlTests
{
    [TestMethod]
    public void Parse_Xml_KeepsWhitespace()
    {
        XElement root = XlsxXml.Parse(Encoding.UTF8.GetBytes("<a><t> </t></a>"));

        Assert.AreEqual(" ", root.Element("t")!.Value);
    }

    [TestMethod]
    public void Parse_NotWellFormed_RaisesParseError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => XlsxXml.Parse(Encoding.UTF8.GetBytes("<a>")));

        Assert.AreEqual("xml.etree.ElementTree.ParseError", error.TypeName);
    }

    [TestMethod]
    public void IntegerAttribute_Attribute_IsReadWithInt()
    {
        XElement element = XElement.Parse("<a x=\" 7 \" y=\"z\" big=\"99999999999\"/>");

        Assert.AreEqual(7, XlsxXml.IntegerAttribute(element, "x", 0));
        Assert.AreEqual(3, XlsxXml.IntegerAttribute(element, "missing", 3));
        Assert.AreEqual("invalid literal for int() with base 10: 'z'", Assert.ThrowsExactly<PythonException>(() => XlsxXml.IntegerAttribute(element, "y", 0)).Message);
        Assert.ThrowsExactly<PythonException>(() => XlsxXml.IntegerAttribute(element, "big", 0));
    }
}
