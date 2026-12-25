using Snip.Ignore;

namespace Snip.Walk;

/// <summary>Files and folders whose names differ only by a dot or a space at their end, which Windows takes for one another (ADR-0397).</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsNeighbourNamesTests
{
    private string _directory = "";

    private string Exact => @"\\?\" + _directory;

    [TestInitialize]
    public void CreateTree()
    {
        _directory = Directory.CreateTempSubdirectory("snip-walk-names-").FullName;
        foreach (string file in new[] { @"e\one", @"e \two", @"d\three", @"d.\four", @"x \five", @"x. \six" })
        {
            Directory.CreateDirectory(Path.Join(Exact, Path.GetDirectoryName(file)) + @"\");
            File.WriteAllText(Path.Join(Exact, file), "x");
        }
    }

    // Only behind \\?\ does each name delete its own file.
    [TestCleanup]
    public void DeleteTree() => Directory.Delete(Exact, recursive: true);

    [TestMethod]
    [DataRow("e", "one", "one")]
    [DataRow("e ", "two", "one")]
    [DataRow("d.", "three", "three")]
    [DataRow(@"x. \", "six", "six")]
    public void List_NameEndingInADotOrSpace_ListsTheFolderOfTheUpstreamThatIsAsked(string name, string asRust, string byPlainName)
    {
        string path = Path.Join(_directory, name);

        Assert.AreEqual(asRust, Names(new DiskWalkFileSystem(listsAsRust: true), path));
        Assert.AreEqual(byPlainName, Names(new DiskWalkFileSystem(), path));
    }

    [TestMethod]
    public void List_ExactPath_ListsExactlyThatFolder() =>
        Assert.AreEqual("four", Names(new DiskWalkFileSystem(listsAsRust: true), Exact + @"\d."));

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void List_LinkWhoseNameEndsInADot_IsALink(bool listsAsRust)
    {
        File.CreateSymbolicLink(Exact + @"\link.", "nothing");

        Assert.IsTrue(new DiskWalkFileSystem(listsAsRust).List(_directory).Single(item => item.Name == "link.").IsLink);
    }

    [TestMethod]
    public void Follow_LongPath_FindsTheFileAShortPathWould()
    {
        string folder = Path.Join(_directory, new string('l', 120), new string('m', 120));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Join(folder, "a"), "x");

        DiskWalkFileSystem disk = new();

        Assert.AreEqual(disk.Follow(Path.Join(folder, "a")), disk.Follow(Path.Join(folder, "a.")));
    }

    [TestMethod]
    [DataRow("e ")]
    [DataRow(@"e \.")]
    public async Task WalkAsync_RootEndingInASpace_ReadsItsOwnEntriesAndIgnoreFile(string root)
    {
        File.WriteAllText(Exact + @"\e\.ignore", "two\n");
        File.WriteAllText(Exact + @"\e \.ignore", "skipped\n");
        File.WriteAllText(Exact + @"\e \skipped", "x");

        Assert.AreEqual($@"{root}|{root}\two", string.Join('|', (await WalkAsync(new() { NameOrder = StringComparer.Ordinal }, root)).Entries.Select(entry => entry.Path)));
    }

    [TestMethod]
    [DataRow("e ")]
    [DataRow("x. ")]
    [DataRow(".")]
    public async Task WalkAsync_LinkBackToAFolderEndingInASpace_Ends(string root)
    {
        Directory.CreateSymbolicLink(Exact + @"\e \up", Exact + @"\e ");
        Directory.CreateSymbolicLink(Exact + @"\x. \up", _directory);

        RecordingVisitor visitor = await WalkAsync(new() { FollowLinks = true, NameOrder = StringComparer.Ordinal }, root);

        Assert.IsLessThan(200, visitor.Entries.Count);
        Assert.IsNotEmpty(visitor.Problems);
    }

    private static string Names(DiskWalkFileSystem disk, string path) => string.Join(' ', disk.List(path).Select(item => item.Name));

    private async Task<RecordingVisitor> WalkAsync(WalkOptions options, string root)
    {
        RecordingVisitor visitor = new();
        await new DirectoryWalker(options, new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem()).WalkAsync([root], _directory, visitor);
        return visitor;
    }
}
