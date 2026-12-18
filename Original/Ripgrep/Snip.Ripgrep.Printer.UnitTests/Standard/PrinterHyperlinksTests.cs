using System.Text;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins <see cref="PrinterHyperlinks"/>: the URL it renders and how often it resolves a path.</summary>
[TestClass]
public sealed class PrinterHyperlinksTests
{
    [TestMethod]
    public void Url_SamePathTwice_ResolvesItOnce()
    {
        int resolutions = 0;
        PrinterHyperlinks hyperlinks = new(HyperlinkFormat.Parse("kitty", isWindows: false), "host", string.Empty, path => { resolutions++; return "/d/" + path; }, isWindows: false);

        byte[]? first = hyperlinks.Url("a b.txt", 3, null);
        byte[]? second = hyperlinks.Url("a b.txt", 4, null);
        hyperlinks.Url("c.txt", null, null);

        Assert.AreEqual("file://host/d/a%20b.txt#3", Encoding.UTF8.GetString(first!));
        Assert.AreEqual("file://host/d/a%20b.txt#4", Encoding.UTF8.GetString(second!));
        Assert.AreEqual(2, resolutions);
    }

    [TestMethod]
    public void IsLineDependent_IsTrueOnlyForAFormatWithALine()
    {
        Assert.IsTrue(new PrinterHyperlinks(HyperlinkFormat.Parse("vscode", isWindows: false), "h", string.Empty, path => path, isWindows: false).IsLineDependent);
        Assert.IsFalse(new PrinterHyperlinks(HyperlinkFormat.Parse("file", isWindows: false), "h", string.Empty, path => path, isWindows: false).IsLineDependent);
    }
}
