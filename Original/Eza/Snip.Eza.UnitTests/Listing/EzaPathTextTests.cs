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
    [DataRow("C:\\x", "C:\\", "x")]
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
    [DataRow("/", "", "/")]
    public void Split_OffWindows_SplitsOnSlashOnly(string path, string parent, string fileName)
    {
        (string actualParent, string actualFileName) = EzaPathText.Split(path, windows: false);

        Assert.AreEqual(parent, actualParent);
        Assert.AreEqual(fileName, actualFileName);
    }

    [TestMethod]
    [DataRow("nosuch", "\"nosuch\"")]
    [DataRow("a.txt\r", "\"a.txt\\r\"")]
    [DataRow("C:\\x", "\"C:\\\\x\"")]
    [DataRow("q\"t\n\t\0", "\"q\\\"t\\n\\t\\0\"")]
    [DataRow("it's\u0001", "\"it's\\u{1}\"")]
    public void Quote_EscapesAsRustsDebugDoes(string path, string expected)
    {
        Assert.AreEqual(expected, EzaPathText.Quote(path));
    }
}
