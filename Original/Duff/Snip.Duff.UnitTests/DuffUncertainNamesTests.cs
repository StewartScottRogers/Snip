namespace Snip.Duff;

/// <summary>No file is read or printed under a name that is, or could be, another file's: it is left out with a warning (ADR-0447).</summary>
[TestClass]
public sealed class DuffUncertainNamesTests
{
    private const string Lookalike = "bad\uFFFD";

    // As Snip.UnixPaths reads the name bad, FF; on Windows a name can hold this half of a surrogate pair itself.
    private static readonly string Bad = "bad" + '\udcff';

    private static readonly string ShownBad = OperatingSystem.IsWindows() ? @"bad\uDCFF" : @"bad\xFF";

    [TestMethod]
    [DataRow("-r", "d/bad\uFFFD\nd/ok\n")]
    [DataRow("-re", "d/ok\n")]
    [DataRow("-rt", "d/bad\uFFFD\nd/ok\n")]
    [DataRow("-r0", "d/bad\uFFFD\0d/ok\0")]
    public void Run_Walk_ListsTheLookalikeAndLeavesOutTheOther(string option, string expected)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddFile("d/" + Bad, "x").AddFile("d/" + Lookalike, "x").AddFile("d/ok", "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, option, "-f", string.Empty, "d");

        Assert.AreEqual(new DuffRun(0, expected, $"duff: d/{ShownBad} is a name that is not valid Unicode; skipping\n"), run);
    }

    [TestMethod]
    public void Run_WalkMeetsAFolder_LeavesOutAllOfItUnread()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddDirectory("d").AddDirectory("d/" + Bad).AddFile($"d/{Bad}/a", "x").AddFile("d/b", "x");
        fileSystem.AddFailure($"list:d/{Bad}", new InvalidOperationException("read"));

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, "-r", "d");

        Assert.AreEqual(new DuffRun(0, string.Empty, $"duff: d/{ShownBad} is a name that is not valid Unicode; skipping\n"), run);
    }

    [TestMethod]
    [DataRow("bad\uFFFD")]
    [DataRow("\uFFFD/a")]
    [DataRow("d/\uFFFD/a/")]
    public void Run_GivenNameWithAReplacementCharacter_IsLeftOut(string name)
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(name.TrimEnd('/'), "x").AddFile("ok", "x");
        DuffRun expected = new(0, string.Empty, $"duff: {name.TrimEnd('/')} is a name that may stand for another file's, because it holds U+FFFD; skipping\n");

        Assert.AreEqual(expected, DuffRun.Of(fileSystem, string.Empty, name, "ok"));
        Assert.AreEqual(expected, DuffRun.Of(fileSystem, $"{name}\nok\n"));
        Assert.AreEqual(expected, DuffRun.Of(fileSystem, $"{name}\0ok\0", "-0"));
        Assert.AreEqual(expected with { Error = string.Empty }, DuffRun.Of(fileSystem, string.Empty, "-q", name, "ok"));
    }

    [TestMethod]
    public void Run_GivenNameWithHalfASurrogatePair_IsLeftOut()
    {
        FakeDuffFileSystem fileSystem = new FakeDuffFileSystem().AddFile(Bad, "x").AddFile("ok", "x");

        DuffRun run = DuffRun.Of(fileSystem, string.Empty, Bad, "ok");

        Assert.AreEqual(new DuffRun(0, string.Empty, $"duff: {ShownBad} is a name that is not valid Unicode; skipping\n"), run);
    }

    // Windows keeps any UTF-16 in a name, and a pipe would turn half a pair into U+FFFD, the name of the file beside it.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_WalkOfHalfASurrogatePairOnWindows_ListsOnlyTheFilesItCanName()
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("bad" + '\ud83d', "same").Add(Lookalike, "same").Add("ok", "same").Add("d" + '\ud83d' + @"\a", "same");

        DuffRun run = DuffRun.Of(new DuffCommand(), string.Empty, "-r", "-f", "%n", folder.FullName);

        CollectionAssert.AreEquivalent(new[] { "2", $"{folder.FullName}/{Lookalike}", $"{folder.FullName}/ok", string.Empty }, run.Output.Split('\n'));
        CollectionAssert.AreEquivalent(
            new[] { "bad", "d" }.Select(name => $@"duff: {folder.FullName}/{name}\uD83D is a name that is not valid Unicode; skipping").Append(string.Empty).ToArray(),
            run.Error.Split('\n'));
    }
}
