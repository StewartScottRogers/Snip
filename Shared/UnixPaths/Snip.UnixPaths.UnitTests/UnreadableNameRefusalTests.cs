namespace Snip.UnixPaths;

[TestClass]
public sealed class UnreadableNameRefusalTests
{
    private const string ByteFf = "\uDCFF";

    [TestMethod]
    [DataRow("csv")]
    [DataRow("data")]
    [DataRow("fuzzy")]
    [DataRow("json")]
    [DataRow("view")]
    [DataRow("a-command-added-later")]
    public void Of_WorkingFolderThatIsNotUtf8_Refuses(string command) =>
        Assert.AreEqual(
            $"snip {command}: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done.",
            UnreadableNameRefusal.Of(command, ["f"], windows: false, () => "/e/bad" + ByteFf));

    [TestMethod]
    public void Of_ArgumentThatIsNotUtf8_NamesItsNumber() =>
        Assert.AreEqual(
            "snip view: argument 2 after 'view' is not UTF-8, so the file whose name holds U+FFFD in its place could be taken for it; nothing was done.",
            UnreadableNameRefusal.Of("view", ["-p", "d/bad" + ByteFf], windows: false, () => "/work"));

    [TestMethod]
    public void Of_TextThatIsUtf8_Runs() => Assert.IsNull(UnreadableNameRefusal.Of("view", ["d/bad\uFFFD"], windows: false, () => "/work"));

    [TestMethod]
    [DataRow("disk")]
    [DataRow("duplicates")]
    [DataRow("find")]
    [DataRow("list")]
    [DataRow("search")]
    public void Of_CommandThatOpensByBytes_Runs(string command) =>
        Assert.IsNull(UnreadableNameRefusal.Of(command, ["d/bad" + ByteFf], windows: false, () => "/e/bad" + ByteFf));

    [TestMethod]
    public void Of_OnWindows_Runs() => Assert.IsNull(UnreadableNameRefusal.Of("view", ["f"], windows: true, () => "C:/bad" + ByteFf));
}
