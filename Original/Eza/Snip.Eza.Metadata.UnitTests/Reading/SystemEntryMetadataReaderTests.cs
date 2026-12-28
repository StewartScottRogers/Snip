using System.Runtime.Versioning;

using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

[TestClass]
public sealed class SystemEntryMetadataReaderTests
{
    private static readonly DateTime Modified = new(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    private static readonly DateTime Accessed = new(2021, 3, 4, 5, 6, 7, DateTimeKind.Utc);
    private static readonly DateTime Created = new(2019, 5, 6, 7, 8, 9, DateTimeKind.Utc);

    private string directory = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        directory = Path.Combine(Path.GetTempPath(), "snip-eza-metadata-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
    }

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_FileOnWindows_FillsAttributesAndTimesAndLeavesUnixFieldsNull()
    {
        string path = WriteFile("a.txt", "hi\n");
        File.SetCreationTimeUtc(path, Created);
        File.SetLastAccessTimeUtc(path, Accessed);
        File.SetLastWriteTimeUtc(path, Modified);

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(path);

        Assert.AreEqual(EntryKind.File, metadata.Kind);
        Assert.AreEqual(3L, metadata.Length);
        Assert.AreEqual(new DateTimeOffset(Modified), metadata.Modified);
        Assert.AreEqual(new DateTimeOffset(Accessed), metadata.Accessed);
        Assert.AreEqual(new DateTimeOffset(Modified), metadata.Changed, "eza on Windows shows the modified time for --changed.");
        Assert.AreEqual(new DateTimeOffset(Created), metadata.Created);
        Assert.AreEqual(File.GetAttributes(path), metadata.WindowsAttributes);
        Assert.IsNull(metadata.UnixMode);
        Assert.IsNull(metadata.LinkCount);
        Assert.IsNull(metadata.Inode);
        Assert.IsNull(metadata.AllocatedBytes);
        Assert.IsNull(metadata.UserId);
        Assert.IsNull(metadata.UserName);
        Assert.IsNull(metadata.GroupId);
        Assert.IsNull(metadata.GroupName);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_DirectoryOnWindows_IsADirectoryOfLengthZero()
    {
        string path = Path.Combine(directory, "d");
        Directory.CreateDirectory(path);

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(path);

        Assert.AreEqual(EntryKind.Directory, metadata.Kind);
        Assert.AreEqual(0L, metadata.Length);
        Assert.IsTrue(metadata.WindowsAttributes!.Value.HasFlag(FileAttributes.Directory));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_DirectorySymlinkOnWindows_IsASymlink()
    {
        string target = Path.Combine(directory, "target");
        Directory.CreateDirectory(target);
        string link = Path.Combine(directory, "link");
        try
        {
            Directory.CreateSymbolicLink(link, target);
        }
        catch (IOException)
        {
            Assert.Inconclusive("Creating a symbolic link needs Developer Mode or elevation on this machine.");
        }
        catch (UnauthorizedAccessException)
        {
            Assert.Inconclusive("Creating a symbolic link needs Developer Mode or elevation on this machine.");
        }

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(link);

        Assert.AreEqual(EntryKind.Symlink, metadata.Kind);
    }

    [TestMethod]
    public void Read_MissingEntry_ThrowsIOException()
    {
        string path = Path.Combine(directory, "missing");

        Assert.Throws<IOException>(() => new SystemEntryMetadataReader().Read(path));
    }

    [TestMethod]
    [DataRow("a\0b")]
    [DataRow("\0")]
    [DataRow("missing\0")]
    public void Read_PathWithNul_SaysWhatEzaSaysAndReadsNothing(string name)
    {
        WriteFile("a", "x");
        string path = Path.Combine(directory, name);

        NulInPathException exception = Assert.ThrowsExactly<NulInPathException>(() => new SystemEntryMetadataReader().Read(path));

        Assert.AreEqual(new NulInPathException(OperatingSystem.IsWindows()).Message, exception.Message);
    }

    [TestMethod]
    [DataRow(true, "strings passed to WinAPI cannot contain NULs")]
    [DataRow(false, "file name contained an unexpected NUL byte")]
    public void NulInPathException_Message_IsThatOfEzasBuild(bool windows, string message) =>
        Assert.AreEqual(message, new NulInPathException(windows).Message);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("", 3)]
    [DataRow(" ", 123)]
    [DataRow("   ", 123)]
    [DataRow("*", 123)]
    [DataRow("a\"b", 123)]
    [DataRow("nul", 1)]
    [DataRow("snip-no-such-file", 2)]
    [DataRow("snip-no-such-directory/x", 3)]
    public void Read_NameWindowsCannotRead_HoldsTheErrorNumberMeasuredFromEza(string path, int error)
    {
        IOException exception = Assert.ThrowsExactly<IOException>(() => new SystemEntryMetadataReader().Read(path));

        Assert.AreEqual(error, exception.HResult);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_MissingEntryOfALongPath_KeepsTheErrorNumberOfDotNet()
    {
        string path = Path.Combine(directory, new string('x', 200), new string('y', 200));

        IOException exception = Assert.Throws<IOException>(() => new SystemEntryMetadataReader().Read(path));

        Assert.AreEqual(unchecked((int)0x80070003), exception.HResult);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Read_FileWithASeparatorAfterItsName_IsNotADirectory()
    {
        string path = WriteFile("a.txt", "x");

        IOException exception = Assert.ThrowsExactly<IOException>(() => new SystemEntryMetadataReader().Read(path + "/"));

        Assert.AreEqual(267, exception.HResult);
        Assert.AreEqual(EntryKind.Directory, new SystemEntryMetadataReader().Read(directory + "/").Kind);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ErrorOf_PathThatCanBeRead_IsTheNumberGiven() => Assert.AreEqual(77, WindowsPathRefusal.ErrorOf(directory, 77));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void Read_FileOnUnix_FillsModeLinksInodeOwnersAndLeavesAttributesNull()
    {
        string path = WriteFile("a.txt", "hi\n");
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
        File.SetLastWriteTimeUtc(path, Modified);
        File.SetLastAccessTimeUtc(path, Accessed);

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(path);

        Assert.AreEqual(EntryKind.File, metadata.Kind);
        Assert.AreEqual(3L, metadata.Length);
        Assert.AreEqual(new DateTimeOffset(Modified), metadata.Modified);
        Assert.AreEqual(new DateTimeOffset(Accessed), metadata.Accessed);
        Assert.IsNotNull(metadata.Changed);
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead, metadata.UnixMode);
        Assert.AreEqual(1L, metadata.LinkCount);
        Assert.IsTrue(metadata.Inode > 0UL);
        Assert.IsTrue(metadata.AllocatedBytes >= 0L);
        Assert.AreEqual(0L, metadata.AllocatedBytes % 512);
        Assert.IsNotNull(metadata.UserId);
        Assert.AreEqual(Environment.UserName, metadata.UserName);
        Assert.IsNotNull(metadata.GroupId);
        Assert.IsNull(metadata.WindowsAttributes);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_DirectoryOnUnix_IsADirectoryWithALinkCount()
    {
        string path = Path.Combine(directory, "d");
        Directory.CreateDirectory(path);

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(path);

        Assert.AreEqual(EntryKind.Directory, metadata.Kind);
        Assert.IsTrue(metadata.LinkCount >= 1L);
        Assert.IsNull(metadata.WindowsAttributes);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Read_SymlinkOnUnix_IsTheLinkNotItsTarget()
    {
        string target = WriteFile("target.txt", "a longer target body");
        string link = Path.Combine(directory, "link");
        File.CreateSymbolicLink(link, "target.txt");

        EntryMetadata metadata = new SystemEntryMetadataReader().Read(link);

        Assert.AreEqual(EntryKind.Symlink, metadata.Kind);
        Assert.AreEqual((long)"target.txt".Length, metadata.Length);
        Assert.AreNotEqual(new SystemEntryMetadataReader().Read(target).Inode, metadata.Inode);
    }

    // ext4, btrfs, xfs, tmpfs and overlayfs record a birth time; the temporary directory is on one of them.
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public void Read_FileAndLinkOnLinux_GivesEachItsOwnBirthTime()
    {
        string target = WriteFile("target.txt", "x");
        DateTimeOffset? born = new SystemEntryMetadataReader().Read(target).Created;
        Thread.SpinWait(10_000_000);
        File.SetLastWriteTimeUtc(target, Modified);
        string link = Path.Combine(directory, "link");
        File.CreateSymbolicLink(link, "target.txt");

        Assert.IsNotNull(born);
        Assert.AreEqual(born, new SystemEntryMetadataReader().Read(target).Created);
        Assert.IsTrue(new SystemEntryMetadataReader().Read(link).Created > born);
        Assert.AreEqual(born, new SystemLinkTargetMetadataReader().Read(link)?.Created);
    }

    private string WriteFile(string name, string contents)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path, contents);
        return path;
    }
}
