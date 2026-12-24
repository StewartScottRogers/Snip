using System.Xml.Linq;

namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class PropertyListReaderTests
{
    [TestMethod]
    public void Read_Values_BecomeDictionariesListsStringsAndElements()
    {
        using StringReader reader = new("<plist><dict><integer>0</integer><key>a</key><array><string>s</string><true/></array><key>b</key><dict/></dict></plist>");

        object value = PropertyListReader.Read(reader);

        Dictionary<string, object> root = (Dictionary<string, object>)value;
        Assert.HasCount(2, root);
        List<object> array = (List<object>)root["a"];
        Assert.AreEqual("s", array[0]);
        Assert.AreEqual("true", ((XElement)array[1]).Name.LocalName);
        Assert.IsInstanceOfType<Dictionary<string, object>>(root["b"]);
    }

    [TestMethod]
    public void Read_DeclarationAfterAComment_IsRead()
    {
        using StringReader reader = new("<!-- licence -->\n<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<plist><string>s</string></plist>");

        object value = PropertyListReader.Read(reader);

        Assert.AreEqual("s", value);
    }

    [TestMethod]
    public void Read_UnterminatedDeclaration_IsNotXml()
    {
        using StringReader reader = new("<?xml version=\"1.0\"<plist/>");

        Assert.ThrowsExactly<ThemeReadException>(() => PropertyListReader.Read(reader));
    }

    [TestMethod]
    [DataRow("array", "")]
    [DataRow("dict", "<key>a</key>")]
    public void Read_ValuesNestedFarTooDeeply_AreRefused(string element, string before)
    {
        const int Depth = 100_000;
        using StringReader reader = new("<plist>" + string.Concat(Enumerable.Repeat($"<{element}>{before}", Depth)) + string.Concat(Enumerable.Repeat($"</{element}>", Depth)) + "</plist>");

        ThemeReadException refused = Assert.ThrowsExactly<ThemeReadException>(() => PropertyListReader.Read(reader));

        Assert.IsNull(refused.InnerException);
    }
}
