using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// The real <c>lstat</c> on Linux and macOS, through <see cref="SystemScanFileSystem"/> as <c>snip disk</c> builds it, on
/// files in a temporary directory. Coverage is measured on Windows, where these do not run; CI runs them on Linux and macOS.
/// </summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class LibcFileStatusReaderTests
{
    private string _directory = "";

    [TestInitialize]
    public void CreateTree()
    {
        _directory = Directory.CreateTempSubdirectory("snip-gdu-libc-").FullName;
        Directory.CreateDirectory(Path.Join(_directory, "t", "sub"));
        File.WriteAllBytes(Path.Join(_directory, "t", "file"), new byte[5000]);
        using FileStream sparse = File.Create(Path.Join(_directory, "t", "sparse"));
        sparse.SetLength(1_000_000);
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void ForThisMachine_OnLinuxOrMacOS_FindsAnLStatThatReadsTheRoot()
    {
        LibcFileStatusReader? reader = LibcFileStatusReader.ForThisMachine();

        Assert.IsNotNull(reader);
        Assert.IsNull(reader.ReadWithoutFollowing(Path.Join(_directory, "nosuch")));
    }

    [TestMethod]
    public void ReadDirectory_ThisMachine_GivesEachEntrysAllocatedBlocksTimes512()
    {
        LibcFileStatusReader reader = LibcFileStatusReader.ForThisMachine()!;
        SystemScanFileSystem disk = new();

        Dictionary<string, ScanEntry> entries = disk.ReadDirectory(Path.Join(_directory, "t")).ToDictionary(entry => entry.Name, StringComparer.Ordinal);

        foreach (ScanEntry entry in entries.Values)
        {
            UnixFileStatus status = reader.ReadWithoutFollowing(entry.FullPath)!.Value;
            Assert.AreEqual(status.AllocatedBlocks * 512, entry.DiskUsage, entry.Name);
            Assert.AreEqual(status.Inode, entry.Inode, entry.Name);
            Assert.AreEqual(status.Device, entry.Device, entry.Name);
        }

        ScanEntry file = entries["file"];
        Assert.AreEqual(5000, file.ApparentSize);
        Assert.AreEqual(5000, reader.ReadWithoutFollowing(file.FullPath)!.Value.Size);
        Assert.AreEqual(0, file.DiskUsage % 512);
        Assert.IsGreaterThanOrEqualTo(5000, file.DiskUsage);
        Assert.AreEqual(1, file.LinkCount);
        Assert.IsLessThan(1_000_000, entries["sparse"].DiskUsage, "a file extended without writing is sparse");
        Assert.AreEqual(0, entries["sub"].ApparentSize);
        Assert.AreEqual(2, entries["sub"].LinkCount);
    }

    [TestMethod]
    public async Task ScanAsync_TwoHardLinksToOneFile_CountsItsSizeOnceAndFlagsBoth()
    {
        string file = Path.Join(_directory, "t", "file");
        string hard = Path.Join(_directory, "t", "sub", "hard");
        Assert.AreEqual(0, Link(Encoding.UTF8.GetBytes(file + "\0"), Encoding.UTF8.GetBytes(hard + "\0")), "link(2)");
        DirectoryScanner scanner = new(new SystemScanFileSystem(), new IncludeEverythingScanFilter(), new ScanOptions { Sequential = true });

        ScanOutcome outcome = await scanner.ScanAsync([Path.Join(_directory, "t")], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        DiskFile first = (DiskFile)root.Children.Single(child => child.Name == "file");
        DiskDirectory sub = (DiskDirectory)root.Children.Single(child => child.Name == "sub");
        DiskFile second = (DiskFile)sub.Children.Single();
        Assert.AreEqual(DiskItemFlag.HardLink, first.Flag);
        Assert.AreEqual(DiskItemFlag.HardLink, second.Flag);
        Assert.AreEqual(first.Inode, second.Inode);
        Assert.AreEqual(5000 + 1_000_000, root.ApparentSize, "the hard-linked file's size counts once");
        Assert.AreEqual(0, sub.ApparentSize, "its second link adds nothing to the directory it is in");
    }


    private static int Link(byte[] existing, byte[] created) =>
        OperatingSystem.IsMacOS() ? MacLink(existing, created) : LinuxLink(existing, created);

    [DllImport("libc.so.6", EntryPoint = "link")]
    private static extern int LinuxLink(byte[] existing, byte[] created);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "link")]
    private static extern int MacLink(byte[] existing, byte[] created);
}
