namespace Snip.Fd.Output;

[TestClass]
public sealed class FdHyperlinkTests
{
    [TestMethod]
    [DataRow("a.txt", "file://box/work/a.txt")]
    [DataRow("./a.txt", "file://box/work/a.txt")]
    [DataRow(".//./a", "file://box/work/./a")]
    [DataRow("../a", "file://box/work/../a")]
    [DataRow(".hidden", "file://box/work/.hidden")]
    [DataRow(".", "file://box/work/")]
    [DataRow("/etc/a", "file://box/etc/a")]
    [DataRow("a b#%?.txt", "file://box/work/a%20b%23%25%3F.txt")]
    [DataRow("é:-_~", "file://box/work/%C3%A9:-_~")]
    [DataRow("a\\b", "file://box/work/a%5Cb")]
    [DataRow("", "file://box/work/")]
    [DataRow("..", "file://box/work/..")]
    public void UrlFor_OffWindows_PutsTheHostAndTheFullPathEncoded(string path, string url) =>
        Assert.AreEqual(url, new FdHyperlink("/work", "box", isWindows: false).UrlFor(path));

    [TestMethod]
    public void UrlFor_InARootDirectory_AddsNoSecondSlash() => Assert.AreEqual("file://box/a", new FdHyperlink("/", "box", isWindows: false).UrlFor("a"));

    [TestMethod]
    public void UrlFor_ANameWithEscapeAndBellSequences_CannotEndTheLink() =>
        Assert.AreEqual(
            "file://box/work/%1B%5D8%3B%3Bevil%07%1B%5C%0A%C2%9D",
            new FdHyperlink("/work", "box", isWindows: false).UrlFor("\u001b]8;;evil\u0007\u001b\\\n\u009d"));

    [TestMethod]
    public void UrlFor_ANameThatIsNotUtf8_EncodesItsOwnBytes() =>
        Assert.AreEqual("file://box/work/%FF", new FdHyperlink("/work", "box", isWindows: false).UrlFor("\uDCFF"));

    [TestMethod]
    [DataRow(@"C:\work", @".\sub\a b", "file:///C:/work/sub/a%20b")]
    [DataRow(@"C:\work", "sub/a", "file:///C:/work/sub/a")]
    [DataRow(@"C:\work", "/a", "file:///C:/a")]
    [DataRow(@"C:\work", @"\", "file:///C:/")]
    [DataRow(@"C:\work", "", "file:///C:/work/")]
    [DataRow(@"C:\work", @"\\?\x", "file://///%3F/x")]
    [DataRow(@"C:\", "a", "file:///C:/a")]
    [DataRow(@"C:\work", @"D:\a", "file:///D:/a")]
    [DataRow(@"C:\work", "D:a", "file:///D:a")]
    [DataRow(@"C:\work", @"\a", "file:///C:/a")]
    [DataRow(@"C:\work", @"\\server\share\a", "file://///server/share/a")]
    [DataRow(@"C:\work", @"\\?\D:\a", "file:///D:/a")]
    [DataRow(@"C:\work", @"\\?\UNC\server\share", "file://///server/share")]
    [DataRow(@"C:\work", @"\\?\Volume{1}\a", "file://///%3F/Volume%7B1%7D/a")]
    [DataRow(@"C:\work", "😃", "file:///C:/work/%F0%9F%98%83")]
    public void UrlFor_OnWindows_WritesSlashesAndEncodesTheRest(string directory, string path, string url) =>
        Assert.AreEqual(url, new FdHyperlink(directory, "/", isWindows: true).UrlFor(path));

    // An attribute cannot hold half a surrogate pair, so it is written here.
    [TestMethod]
    public void UrlFor_HalfASurrogatePairOnWindows_EncodesTheBytesItsNumberWouldHave() =>
        Assert.AreEqual("file:///C:/work/%ED%A0%80x", new FdHyperlink(@"C:\work", "/", isWindows: true).UrlFor("\uD800x"));

    [TestMethod]
    public void FormatResult_WithAnAddress_PutsTheLinkAroundThePathAndBeforeTheEnd()
    {
        FdResultFormatter formatter = new(new FdOutputSettings('/', null, false, false, null));

        Assert.AreEqual("\u001b]8;;file:///a\u001b\\a/\u001b]8;;\u001b\\\n", formatter.FormatResult("a", isDirectory: true, nameStyle: null, url: "file:///a"));
    }
}
