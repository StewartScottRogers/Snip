namespace Snip.Gdu.Scanner.Windows;

/// <summary>A directory <c>long folder name</c> reached by its 8.3 short name (ADR-0389). Inconclusive where the disk makes none.</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class ShortNameTests
{
    private readonly SystemScanFileSystem _disk = new();
    private readonly string _top = Directory.CreateTempSubdirectory("snip-gdu-short-").FullName;

    private string Long => Path.Join(_top, "long folder name");

    private string Short => Path.Join(_top, "LONGFO~1");

    [TestInitialize]
    public void CreateTree()
    {
        Directory.CreateDirectory(Path.Join(Long, "inner folder"));
        File.WriteAllText(Path.Join(Long, "some long file.txt"), "text");
        if (!Directory.Exists(Short))
        {
            Assert.Inconclusive("The disk of the temporary directory makes no short names.");
        }
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(_top, recursive: true);

    [TestMethod]
    public void GetFullPath_ShortName_StaysShort()
    {
        Assert.AreEqual(Short, _disk.GetFullPath(Short + @"\"));
        Assert.AreEqual(Short, _disk.GetFullPath(Path.Join(Short, "inner folder", "..")));
        Assert.AreEqual(Long, _disk.GetFullPath(Long));
    }

    [TestMethod]
    public void GetEntry_ShortName_HasThePathAsGiven()
    {
        Assert.AreEqual((Short, ScanEntryKind.Directory), PathAndKind(_disk.GetEntry(Short)!));
        Assert.AreEqual((Path.Join(Short, "SOMELO~1.TXT"), ScanEntryKind.RegularFile), PathAndKind(_disk.GetEntry(Path.Join(Short, "SOMELO~1.TXT"))!));
    }

    [TestMethod]
    public void ReadDirectory_ShortName_ListsLongNamesBelowThePathAsGiven() =>
        CollectionAssert.AreEquivalent(
            new[] { Path.Join(Short, "inner folder"), Path.Join(Short, "some long file.txt") },
            _disk.ReadDirectory(Short).Select(entry => entry.FullPath).ToArray());

    [TestMethod]
    [DataRow(@"LONGFO~1\SOMELO~1.TXT")]
    [DataRow(@"longfo~1\INNERF~1\..\some LONG file.txt")]
    public void Evaluate_ShortNames_AreTheLongOnesAsInGosEvalSymlinks(string path) =>
        Assert.AreEqual(Path.Join(EvaluatedLinkPath.Evaluate(_top, _disk), "long folder name", "some long file.txt"), EvaluatedLinkPath.Evaluate(Path.Join(_top, path), _disk));

    [TestMethod]
    public void Find_ShortOrOtherCaseOrNothing_IsTheEntryAsHeldOrNull()
    {
        Assert.AreEqual("long folder name", HeldDirectoryEntry.Find(Short)!.Name);
        Assert.AreEqual("long folder name", HeldDirectoryEntry.Find(Long.ToUpperInvariant())!.Name);
        Assert.IsNull(HeldDirectoryEntry.Find(Path.Join(Short, "none")));
    }

    private static (string FullPath, ScanEntryKind Kind) PathAndKind(ScanEntry entry) => (entry.FullPath, entry.Kind);
}
