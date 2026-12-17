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
}
