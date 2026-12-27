namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>Reading zone files from a disk, whose paths come from <c>TZ</c> and are untrusted.</summary>
[TestClass]
public sealed class JqZoneSourceTests
{
    private string folder = string.Empty;

    [TestInitialize]
    public void CreateFolder() => folder = Directory.CreateTempSubdirectory("snip-jq-zones-").FullName;

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    public void ReadDiskFile_OfAFile_GivesItsBytes()
    {
        JqZoneSource source = JqZoneSource.OfThisDisk("/zones");

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, source.ReadFile(FileOf([1, 2, 3])));
        Assert.AreEqual("/zones", source.FolderVariable);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(JqZoneSource.LongestFile + 1)]
    public void ReadDiskFile_OfAFileWithoutALengthOrTooLong_GivesNothing(int length)
    {
        Assert.IsNull(JqZoneSource.ReadDiskFile(FileOf(new byte[length])));
    }

    [TestMethod]
    public void ReadDiskFile_OfAFolderAMissingFileOrNoPath_GivesNothing()
    {
        Assert.IsNull(JqZoneSource.ReadDiskFile(folder));
        Assert.IsNull(JqZoneSource.ReadDiskFile(Path.Combine(folder, "missing")));
        Assert.IsNull(JqZoneSource.ReadDiskFile(string.Empty));
    }

    [TestMethod]
    public void ReadDiskFile_OfALink_ReadsWhatItLeadsTo()
    {
        string target = FileOf([7]);
        string link = Path.Combine(folder, "link");
        File.WriteAllBytes(link, [8]);

        CollectionAssert.AreEqual(new byte[] { 7 }, JqZoneSource.ReadDiskFile(link, _ => new FileInfo(target)));
    }

    [TestMethod]
    public void ReadDiskFile_OfALinkThatCannotBeFollowed_GivesNothing()
    {
        Assert.IsNull(JqZoneSource.ReadDiskFile(FileOf([1]), _ => throw new IOException("Too many links.")));
    }

    [TestMethod]
    public void Constructor_WithoutAReader_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqZoneSource(null!));
    }

    private string FileOf(byte[] bytes)
    {
        string path = Path.Combine(folder, "zone");
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
