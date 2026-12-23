namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class ArchiveEntryPathTests
{
    [TestMethod]
    [DataRow("a/b.txt", "a|b.txt")]
    [DataRow("/a//./b/", "a|b")]
    [DataRow("../../etc/../passwd", "etc|passwd")]
    [DataRow("..", "")]
    [DataRow("", "")]
    [DataRow("a\0b/c", "c")]
    [DataRow("C:/x\\y", "C:|x\\y")]
    public void NamesOf_OffWindows_KeepsOnlyNamesBelowTheArchive(string path, string expected)
    {
        string[] names = ArchiveEntryPath.NamesOf(path, windows: false);

        Assert.AreEqual(expected, string.Join('|', names));
    }

    [TestMethod]
    [DataRow("C:/x\\y", "x|y")]
    [DataRow("..\\..\\up", "up")]
    [DataRow("a/D:rest/b", "a|b")]
    [DataRow("ü:x/:y", "ü:x|:y")]
    [DataRow("a", "a")]
    public void NamesOf_OnWindows_SplitsAtBackslashesAndDropsDrives(string path, string expected)
    {
        string[] names = ArchiveEntryPath.NamesOf(path, windows: true);

        Assert.AreEqual(expected, string.Join('|', names));
    }
}
