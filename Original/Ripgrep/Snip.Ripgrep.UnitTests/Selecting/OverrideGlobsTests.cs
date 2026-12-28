namespace Snip.Ripgrep.Selecting;

[TestClass]
public sealed class OverrideGlobsTests
{
    private static readonly string WorkingDirectory = Path.Join(Path.GetTempPath(), "w");

    [TestMethod]
    [DataRow("*.cs", "a/b.cs", false, "Selected")]
    [DataRow("*.cs", "a/b.txt", false, "Rejected")]
    [DataRow("*.cs", "a", true, "NoOpinion")]
    [DataRow("!*.cs", "b.cs", false, "Rejected")]
    [DataRow("!*.cs", "b.txt", false, "NoOpinion")]
    [DataRow("/b.cs", "./b.cs", false, "Selected")]
    [DataRow("/b.cs", "a/b.cs", false, "Rejected")]
    [DataRow("*.CS", "b.cs", false, "Rejected")]
    [DataRow("#x", "b.cs", false, "NoOpinion")]
    [DataRow("  ", "b.cs", false, "NoOpinion")]
    [DataRow("/", "b.cs", false, "NoOpinion")]
    [DataRow("!", "b.cs", false, "NoOpinion")]
    [DataRow("b.cs  ", "b.cs", false, "Selected")]
    [DataRow("b\\ ", "b ", false, "Selected")]
    [DataRow("b\\\\ ", "b ", false, "Rejected")]
    public void Judge_OneGlob_DecidesAsRgDoes(string glob, string path, bool isDirectory, string expected) =>
        Assert.AreEqual(expected, new OverrideGlobs([glob], [], false, WorkingDirectory, isWindows: false).Judge(path, isDirectory).ToString());

    [TestMethod]
    public void Judge_SeveralGlobs_TheLastThatMatchesDecides()
    {
        OverrideGlobs globs = new(["*.cs", "!b.cs"], ["B.CS"], false, WorkingDirectory, isWindows: false);

        Assert.AreEqual(OverrideVerdict.Selected, globs.Judge("b.cs", false));
        Assert.AreEqual(OverrideVerdict.Rejected, new OverrideGlobs(["*.cs", "!b.cs"], [], false, WorkingDirectory, isWindows: false).Judge("b.cs", false));
    }

    [TestMethod]
    public void Judge_CaseInsensitive_AppliesToEveryGlob() =>
        Assert.AreEqual(OverrideVerdict.Selected, new OverrideGlobs(["*.CS"], [], true, WorkingDirectory, isWindows: false).Judge("b.cs", false));

    [TestMethod]
    public void Judge_FullPathBelowTheWorkingDirectory_AnchorsThere() =>
        Assert.AreEqual(OverrideVerdict.Selected, new OverrideGlobs(["/a/b.cs"], [], false, WorkingDirectory, isWindows: false).Judge(Path.Join(WorkingDirectory, "a", "b.cs"), false));

    [TestMethod]
    [DataRow("a[b", "error parsing glob 'a[b': unclosed character class; missing ']'")]
    [DataRow("!a[b", "error parsing glob '!a[b': unclosed character class; missing ']'")]
    [DataRow("[z-a]", "error parsing glob '[z-a]': invalid range; 'z' > 'a'")]
    [DataRow("a}", "error parsing glob 'a}': unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    [DataRow("{a", "error parsing glob '{a': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("a\\", "error parsing glob 'a\\': dangling '\\'")]
    public void Constructor_InvalidGlob_StopsWithRgsText(string glob, string expected)
    {
        RipgrepStoppedException stopped = Assert.ThrowsExactly<RipgrepStoppedException>(() => new OverrideGlobs([glob], [], false, WorkingDirectory, isWindows: false));

        Assert.AreEqual("rg: " + expected, stopped.Message);
    }

    [TestMethod]
    public void Constructor_Over100NestedGroups_StopsWithRgsText()
    {
        string glob = new string('{', 101) + "a" + new string('}', 101);

        RipgrepStoppedException stopped = Assert.ThrowsExactly<RipgrepStoppedException>(() => new OverrideGlobs([glob], [], false, WorkingDirectory, isWindows: false));

        Assert.AreEqual($"rg: error parsing glob '{glob}': alternate groups nested too deeply", stopped.Message);
    }
}
