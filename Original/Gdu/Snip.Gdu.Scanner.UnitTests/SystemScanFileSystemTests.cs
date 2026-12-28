namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class SystemScanFileSystemTests
{
    private string _directory = "";

    [TestInitialize]
    public void CreateTree()
    {
        _directory = Directory.CreateTempSubdirectory("snip-gdu-disk-").FullName;
        Directory.CreateDirectory(Path.Join(_directory, "folder"));
        File.WriteAllBytes(Path.Join(_directory, "file"), new byte[5000]);
        File.CreateSymbolicLink(Path.Join(_directory, "link"), "file");
        File.CreateSymbolicLink(Path.Join(_directory, "broken"), "nothing");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void ReadDirectory_AsOnWindows_GivesApparentSizesAsDiskUsage()
    {
        SystemScanFileSystem disk = new(windows: true);

        ScanEntry[] entries = [.. disk.ReadDirectory(_directory).OrderBy(entry => entry.Name, StringComparer.Ordinal)];

        Assert.AreEqual("broken:SymbolicLink:0 file:RegularFile:5000 folder:Directory:0 link:SymbolicLink:0", Describe(entries));
        Assert.AreEqual(5000, entries[1].DiskUsage);
        Assert.AreEqual(Path.Join(_directory, "file"), entries[1].FullPath);
    }

    [TestMethod]
    public void ReadDirectory_AsOffWindows_RoundsUpToBlocksAndSizesLinksByTheirTarget_GivesDirectoriesNoApparentSize()
    {
        SystemScanFileSystem disk = new(windows: false);

        ScanEntry[] entries = [.. disk.ReadDirectory(_directory).OrderBy(entry => entry.Name, StringComparer.Ordinal)];

        Assert.AreEqual("broken:SymbolicLink:7 file:RegularFile:5000 folder:Directory:0 link:SymbolicLink:4", Describe(entries));
        Assert.AreEqual(8192, entries[1].DiskUsage);
        Assert.AreEqual(4096, entries[2].DiskUsage);
    }

    [TestMethod]
    public void ReadDirectory_OnAFile_ThrowsGosText()
    {
        SystemScanFileSystem disk = new(windows: true);
        string file = Path.Join(_directory, "file");

        DirectoryReadException failure = Assert.ThrowsExactly<DirectoryReadException>(() => disk.ReadDirectory(file));

        Assert.AreEqual("The system cannot find the path specified.", failure.Message);
    }

    [TestMethod]
    public void GetEntry_EachKind_ReadsItOrNothing()
    {
        SystemScanFileSystem disk = new();

        Assert.AreEqual(ScanEntryKind.RegularFile, disk.GetEntry(Path.Join(_directory, "file"))!.Kind);
        Assert.AreEqual(ScanEntryKind.Directory, disk.GetEntry(Path.Join(_directory, "folder"))!.Kind);
        Assert.AreEqual(ScanEntryKind.SymbolicLink, disk.GetEntry(Path.Join(_directory, "broken"))!.Kind);
        Assert.IsNull(disk.GetEntry(Path.Join(_directory, "nosuch")));
    }

    // The C library would read each as the path before the NUL, which is there.
    [TestMethod]
    [DataRow("file\0x")]
    [DataRow("folder\0")]
    [DataRow("link\0x")]
    public void PathThatHoldsNul_LeadsNowhere(string name)
    {
        SystemScanFileSystem disk = new();
        string path = Path.Join(_directory, name);

        Assert.IsNull(disk.GetEntry(path));
        Assert.IsNull(disk.ReadLinkText(path));
        Assert.IsNull(disk.GetLinkTarget(path));
        Assert.IsNull(EvaluatedLinkPath.Evaluate(path, disk));
    }

    [TestMethod]
    public void GetLinkTarget_LiveAndBrokenLinks_GivesTheTargetOrNothing()
    {
        SystemScanFileSystem disk = new();

        Assert.AreEqual(5000, disk.GetLinkTarget(Path.Join(_directory, "link"))!.ApparentSize);
        Assert.IsNull(disk.GetLinkTarget(Path.Join(_directory, "broken")));
    }

    [TestMethod]
    public void GetLinkTarget_LinkToADirectoryAndToItself_GivesTheDirectoryAndNothing()
    {
        File.CreateSymbolicLink(Path.Join(_directory, "loop"), "loop");
        Directory.CreateSymbolicLink(Path.Join(_directory, "tofolder"), "folder");
        SystemScanFileSystem disk = new();

        Assert.AreEqual(ScanEntryKind.Directory, disk.GetLinkTarget(Path.Join(_directory, "tofolder"))!.Kind);
        Assert.IsNull(disk.GetLinkTarget(Path.Join(_directory, "loop")));
    }

    [TestMethod]
    public void ReadDirectory_ThroughALink_ListsWhatItLeadsToUnderTheLinksPath()
    {
        string link = Path.Join(_directory, "tofolder");
        Directory.CreateSymbolicLink(link, "folder");
        File.WriteAllText(Path.Join(_directory, "folder", "inner"), "x");

        Assert.AreEqual(Path.Join(link, "inner"), new SystemScanFileSystem().ReadDirectory(link).Single().FullPath);
    }

    [TestMethod]
    public void ReadLinkText_RelativeLinkNamedLikeAVolume_IsItsOwnText()
    {
        File.CreateSymbolicLink(Path.Join(_directory, "odd"), "Volume{x}");

        Assert.AreEqual("Volume{x}", ((IScanFileSystem)new SystemScanFileSystem()).ReadLinkText(Path.Join(_directory, "odd")));
    }

    [TestMethod]
    public void GetFullPath_RelativeOrEmptyOrWithTrailingSeparator_IsAbsoluteAndClean()
    {
        SystemScanFileSystem disk = new();
        string expected = Path.Join(_directory, "folder");

        Assert.AreEqual(expected, disk.GetFullPath(Path.Join(_directory, "folder", "..", "folder") + Path.DirectorySeparatorChar));
        Assert.AreEqual(Path.TrimEndingDirectorySeparator(Directory.GetCurrentDirectory()), disk.GetFullPath(string.Empty));
        Assert.AreEqual(Path.DirectorySeparatorChar, disk.DirectorySeparator);
    }

    [TestMethod]
    [DataRow(" ")]
    [DataRow("   ")]
    public void GetFullPath_OnlySpacesAsOnWindows_IsRefusedInTheSystemsWords(string path)
    {
        AbsolutePathException failure = Assert.ThrowsExactly<AbsolutePathException>(() => new SystemScanFileSystem(windows: true).GetFullPath(path));

        Assert.AreEqual("The filename, directory name, or volume label syntax is incorrect.", failure.Message);
    }

    // The first as gdu 6.0.0 answers a root; no command line on Windows can hold the second.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(32_765, "The filename, directory name, or volume label syntax is incorrect.")]
    [DataRow(40_000, "The filename or extension is too long.")]
    public void GetFullPath_LongerThanWindowsTakes_IsRefusedInTheSystemsWords(int length, string expected)
    {
        AbsolutePathException failure = Assert.ThrowsExactly<AbsolutePathException>(() => new SystemScanFileSystem().GetFullPath("/" + new string('a', length)));

        Assert.AreEqual(expected, failure.Message);
    }

    [TestMethod]
    [DataRow(true, "invalid argument")]
    [DataRow(false, "stat a\0b: invalid argument")]
    public void GetFullPath_NulCharacter_IsRefusedInGosWords(bool windows, string expected)
    {
        AbsolutePathException failure = Assert.ThrowsExactly<AbsolutePathException>(() => new SystemScanFileSystem(windows).GetFullPath("a\0b"));

        Assert.AreEqual(expected, failure.Message);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void GetFullPath_OnlySpacesOffWindows_IsANameInTheWorkingDirectory()
    {
        SystemScanFileSystem disk = new();

        Assert.AreEqual(disk.GetFullPath(string.Empty) + "/ ", disk.GetFullPath(" "));
    }

    [TestMethod]
    public void GetMountedDeviceNumbers_ThisMachine_GivesTheMountTableOnLinuxAlone() =>
        Assert.AreEqual(OperatingSystem.IsLinux(), new SystemScanFileSystem().GetMountedDeviceNumbers().Count > 0);

    [TestMethod]
    public void GetMountPoints_ThisMachine_ListsAtLeastOneAbsolutePath()
    {
        IReadOnlyList<string> mounts = new SystemScanFileSystem().GetMountPoints();

        Assert.IsNotEmpty(mounts);
        Assert.IsTrue(mounts.All(Path.IsPathFullyQualified));
    }

    [TestMethod]
    public void DiskUsageOf_EachPlatform_FollowsGdu()
    {
        Assert.AreEqual(1, SystemScanFileSystem.DiskUsageOf(1, windows: true));
        Assert.AreEqual(0, SystemScanFileSystem.DiskUsageOf(0, windows: false));
        Assert.AreEqual(4096, SystemScanFileSystem.DiskUsageOf(4096, windows: false));
        Assert.AreEqual(8192, SystemScanFileSystem.DiskUsageOf(4097, windows: false));
    }

    private static string Describe(IEnumerable<ScanEntry> entries) =>
        string.Join(' ', entries.Select(entry => $"{entry.Name}:{entry.Kind}:{entry.ApparentSize}"));
}
