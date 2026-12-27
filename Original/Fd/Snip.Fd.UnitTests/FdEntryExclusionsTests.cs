using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>The paths <c>-E</c> globs are matched against and the names <c>--ignore-contain</c> looks for, as of Windows and of Unix.</summary>
[TestClass]
public sealed class FdEntryExclusionsTests
{
    [TestMethod]
    [DataRow("./", "./b", "/b", false, true)]
    [DataRow("./", "b", "b", false, true)]
    [DataRow("a", "a/b", "/b", false, true)]
    [DataRow("a/", "a/b", "/b", false, true)]
    [DataRow("./a", "./a/b", "/b", false, true)]
    [DataRow("a", "a\\b", "/b", true, true)]
    [DataRow("a", "a\\b", "/b", false, false)]
    [DataRow(".", "a/b", "/a/b", false, true)]
    [DataRow("a", "ab/c", "/b/c", false, true)]
    [DataRow("a", "x/b", "/b", false, false)]
    [DataRow("a", "ab", "/b", false, false)]
    public void Excludes_AnchoredGlob_IsMatchedWithTheFirstRootsTextTakenOff(string firstRoot, string path, string glob, bool isWindows, bool expected) =>
        Assert.AreEqual(expected, Read(new() { Excludes = [glob] }, firstRoot, isWindows).Excludes(path, isDirectory: false));

    [TestMethod]
    [DataRow("a ", "a", true)]
    [DataRow("a\\ ", "a ", true)]
    [DataRow("a\\ ", "a", false)]
    public void Excludes_TrailingBlank_IsDroppedUnlessItIsEscaped(string glob, string name, bool expected) =>
        Assert.AreEqual(expected, Read(new() { Excludes = [glob] }, "./", isWindows: false).Excludes(name, isDirectory: false));

    [TestMethod]
    [DataRow("a/b", false)]
    [DataRow("a/b", true)]
    [DataRow("../b", false)]
    [DataRow("../b", true)]
    public void HoldsMarker_Name_IsJoinedToTheDirectory(string name, bool isWindows)
    {
        List<string> asked = [];
        FdEntryExclusions? exclusions = FdEntryExclusions.Read(
            new() { IgnoreContain = [name] }, "./", path => { asked.Add(path); return true; }, isWindows, out string? refusal);

        Assert.IsTrue(exclusions!.HoldsMarker(Path.GetFullPath("folder")));
        Assert.IsNull(refusal);
        StringAssert.EndsWith(asked[0].Replace('\\', '/'), "folder/" + name);
    }

    [TestMethod]
    public void None_LeavesNothingOut()
    {
        Assert.IsFalse(FdEntryExclusions.None.Excludes("a", isDirectory: true));
        Assert.IsFalse(FdEntryExclusions.None.HoldsMarker("a"));
    }

    private static FdEntryExclusions Read(FdOptions options, string firstRoot, bool isWindows)
    {
        FdEntryExclusions? exclusions = FdEntryExclusions.Read(options, firstRoot, _ => false, isWindows, out string? refusal);
        Assert.IsNotNull(exclusions, refusal);
        return exclusions;
    }

    [TestMethod]
    public void Excludes_DoubleStarBeforeABackslash_IsReadAsBeforeASlashForWindowsOnly()
    {
        Assert.IsTrue(Read(new() { Excludes = ["**\\"] }, "./", isWindows: true).Excludes("a/b", isDirectory: false));
        Assert.IsNull(FdEntryExclusions.Read(new() { Excludes = ["**\\"] }, "./", Path.Exists, isWindows: false, out string? refusal));
        Assert.IsNotNull(refusal);
    }
}
