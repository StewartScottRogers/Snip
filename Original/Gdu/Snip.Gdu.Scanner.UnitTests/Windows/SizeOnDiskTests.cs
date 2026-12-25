namespace Snip.Gdu.Scanner.Windows;

/// <summary>Reads files whose NTFS attributes are set, on Windows; the halves of a size are joined on every system.</summary>
[TestClass]
public sealed class SizeOnDiskTests
{
    private const int Length = 1_000_000;
    private const long FiveGibibytes = 5L << 30;
    private const string WindowsOnly = "Only Windows has these attributes.";

    private string _directory = "";

    [TestInitialize]
    public void CreateDirectory() => _directory = Directory.CreateTempSubdirectory("snip-gdu-ondisk-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    [DataRow(0u, 4096u, 4096L)]
    [DataRow(1u, 0u, 4294967296L)]
    [DataRow(2u, 0xFFFFFFFFu, 12884901887L)]
    public void Join_BothHalves_IsTheWholeSize(uint high, uint low, long expected) => Assert.AreEqual(expected, SizeOnDisk.Join(high, low));

    [TestMethod]
    [DataRow(0xFFFFFFFFu, 2, true)]
    [DataRow(0xFFFFFFFFu, 0, false)]
    [DataRow(4096u, 2, false)]
    public void IsFailure_NeedsBothTheValueAndAnError(uint low, int error, bool expected) => Assert.AreEqual(expected, SizeOnDisk.IsFailure(low, error));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows, IgnoreMessage = WindowsOnly)]
    public void ReadDirectory_EachAttribute_GivesTheBytesOccupied()
    {
        NtfsFile.Write(PathOf("plain"), Length, compressed: false);
        NtfsFile.Write(PathOf("compressed"), Length, compressed: true);
        NtfsFile.WriteHole(PathOf("sparse"), FiveGibibytes);
        NtfsFile.Write(PathOf("online"), Length, compressed: false);
        File.SetAttributes(PathOf("online"), WindowsDiskUsage.RecallOnOpen);
        SystemScanFileSystem disk = new();

        Dictionary<string, ScanEntry> entries = disk.ReadDirectory(_directory).ToDictionary(entry => entry.Name, StringComparer.Ordinal);

        Assert.AreEqual((Length, Length), SizesOf(entries["plain"]));
        Assert.AreEqual((FiveGibibytes, 0), SizesOf(entries["sparse"]));
        Assert.AreEqual((Length, 0), SizesOf(entries["online"]));
        Assert.AreEqual(Length, entries["compressed"].ApparentSize);
        Assert.IsInRange(1, Length / 2, entries["compressed"].DiskUsage);
        Assert.AreEqual(entries["compressed"].DiskUsage, disk.GetEntry(PathOf("compressed"))!.DiskUsage);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows, IgnoreMessage = WindowsOnly)]
    public void ReadDirectory_SizeOnDiskThatCannotBeRead_GivesTheApparentSize()
    {
        NtfsFile.Write(PathOf("compressed"), Length, compressed: true);
        SystemScanFileSystem disk = new(windows: true, statusReader: null, findSizeOnDisk: _ => null);

        Assert.AreEqual((Length, Length), SizesOf(disk.ReadDirectory(_directory).Single()));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows, IgnoreMessage = WindowsOnly)]
    public void Find_LongPath_IsFound()
    {
        string directory = PathOf(new string('d', 200) + @"\" + new string('e', 200));
        Directory.CreateDirectory(directory);
        string path = Path.Join(directory, "compressed");
        NtfsFile.Write(path, Length, compressed: true);

        Assert.IsInRange(1, Length / 2, SizeOnDisk.Find(path)!.Value);
    }

    // Windows would take each name for the neighbour or the device (BL-918).
    [TestMethod]
    [DataRow("file ")]
    [DataRow("file.")]
    [DataRow("NUL")]
    [OSCondition(OperatingSystems.Windows, IgnoreMessage = WindowsOnly)]
    public void Find_NameWindowsWouldChange_IsThatFilesOwnSize(string name)
    {
        NtfsFile.WriteHole(PathOf("file"), Length);
        string path = @"\\?\" + PathOf(name);
        NtfsFile.Write(path, Length, compressed: true);
        try
        {
            Assert.IsInRange(1, Length / 2, SizeOnDisk.Find(PathOf(name))!.Value);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows, IgnoreMessage = WindowsOnly)]
    public void Find_NothingThereOrPathTooLongForWindows_IsNull()
    {
        Assert.IsNull(SizeOnDisk.Find(PathOf("gone")));
        Assert.IsNull(SizeOnDisk.Find(PathOf(new string('x', 40_000))));
    }

    private string PathOf(string name) => Path.Join(_directory, name);

    private static (long Apparent, long Usage) SizesOf(ScanEntry entry) => (entry.ApparentSize, entry.DiskUsage);
}
