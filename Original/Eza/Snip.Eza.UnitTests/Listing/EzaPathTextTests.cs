using Snip.Eza.Metadata;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaPathTextTests
{
    [TestMethod]
    [DataRow("a.txt", "", "a.txt")]
    [DataRow(".", "", ".")]
    [DataRow("..", "", "..")]
    [DataRow("src/", "", "src")]
    [DataRow("src/main.rs", "src\\", "main.rs")]
    [DataRow("./a.txt", ".\\", "a.txt")]
    [DataRow("./src/.", ".\\", "src")]
    [DataRow("src/../a.txt", "src/..\\", "a.txt")]
    [DataRow("src//main.rs", "src\\", "main.rs")]
    [DataRow("src\\sub", "src\\", "sub")]
    [DataRow("src/./main.rs", "src\\", "main.rs")]
    [DataRow("./src/./sub", "./src\\", "sub")]
    [DataRow("/", "", "\\")]
    [DataRow("\\.", "", "\\")]
    [DataRow("/x", "\\", "x")]
    [DataRow("\\..", "\\", "..")]
    [DataRow("\\x\\y", "\\x\\", "y")]
    [DataRow("C:\\", "", "\\")]
    [DataRow("C:/", "", "\\")]
    [DataRow("c:\\\\", "", "\\")]
    [DataRow("C:\\.", "", "\\")]
    [DataRow("C:", "", "C:")]
    [DataRow("C:.", "", "C:.")]
    [DataRow("C:..", "C:\\", "..")]
    [DataRow("C:x", "C:\\", "x")]
    [DataRow("C:x\\y", "C:x\\", "y")]
    [DataRow("C:\\x", "C:\\\\", "x")]
    [DataRow("C:/x", "C:/\\", "x")]
    [DataRow("C:/./x", "C:/\\", "x")]
    [DataRow("C:\\..", "C:\\\\", "..")]
    [DataRow("C:\\x\\..", "C:\\x\\", "..")]
    [DataRow("C:\\x\\y", "C:\\x\\", "y")]
    [DataRow(@"\\server\share", "", "\\")]
    [DataRow(@"\\server\share\", "", "\\")]
    [DataRow("//server/share", "", "\\")]
    [DataRow(@"\\server\share\x", @"\\server\share\\", "x")]
    [DataRow(@"\\?\C:\", "", "\\")]
    [DataRow(@"\\.\C:\", "", "\\")]
    [DataRow(@"\\?\C:\x", @"\\?\C:\\", "x")]
    [DataRow(@"\\?\UNC\server\share", "", @"\\?\UNC\server\share")]
    [DataRow(@"\\?\UNC\server\share\x", @"\\?\UNC\server\share\\", "x")]
    public void Split_OnWindows_JoinsTheParentWithABackslash(string path, string parent, string fileName)
    {
        (string actualParent, string actualFileName) = EzaPathText.Split(path, windows: true);

        Assert.AreEqual(parent, actualParent);
        Assert.AreEqual(fileName, actualFileName);
    }

    [TestMethod]
    [DataRow("src/main.rs", "src/", "main.rs")]
    [DataRow("src\\sub", "", "src\\sub")]
    [DataRow("/tmp", "/", "tmp")]
    [DataRow("//tmp", "/", "tmp")]
    [DataRow("/../tmp", "/../", "tmp")]
    [DataRow("//tmp/x", "//tmp/", "x")]
    [DataRow("src/./main.rs", "src/", "main.rs")]
    [DataRow("./src/./sub", "./src/", "sub")]
    [DataRow(".//src", "./", "src")]
    [DataRow("//", "", "/")]
    [DataRow("C:x", "", "C:x")]
    [DataRow("/", "", "/")]
    public void Split_OffWindows_SplitsOnSlashOnly(string path, string parent, string fileName)
    {
        (string actualParent, string actualFileName) = EzaPathText.Split(path, windows: false);

        Assert.AreEqual(parent, actualParent);
        Assert.AreEqual(fileName, actualFileName);
    }

    [TestMethod]
    public void ShownAndQuote_ByteThatIsNotUtf8_IsReadAsOneOffWindowsOnly()
    {
        const string Name = "b\uDCFF";

        Assert.AreEqual((Name, RustDebugText.Quote(Name)), (EzaPathText.Shown(Name, windows: true), EzaPathText.Quote(Name, windows: true)));
        Assert.AreEqual(("b\uFFFD", "\"b\\xFF\""), (EzaPathText.Shown(Name, windows: false), EzaPathText.Quote(Name, windows: false)));
    }

    [TestMethod]
    [DataRow("nosuch", "\"nosuch\"")]
    [DataRow("a.txt\r", "\"a.txt\\r\"")]
    [DataRow("C:\\x", "\"C:\\\\x\"")]
    [DataRow("q\"t\n\t\0", "\"q\\\"t\\n\\t\\0\"")]
    [DataRow("it's\u0001", "\"it's\\u{1}\"")]
    public void Quote_EscapesAsRustsDebugDoes(string path, string expected)
    {
        Assert.AreEqual(expected, EzaPathText.Quote(path, windows: true));
        Assert.AreEqual(expected, EzaPathText.Quote(path, windows: false));
    }
}
