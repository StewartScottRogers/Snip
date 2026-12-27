using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Metadata.UnitTests.Reading;

/// <summary>Reads real junctions; the targets are pinned to what eza 0.23.5 prints for the same ones (measured on Windows x64).</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsLinkTests
{
    private const string NoVolume = "Volume{00000000-1111-2222-3333-444444444444}";

    private string directory = string.Empty;
    private string junction = string.Empty;

    [TestInitialize]
    public void CreateDirectory()
    {
        directory = Directory.CreateTempSubdirectory("snip-eza-links-").FullName;
        junction = Path.Join(directory, "junction");
        Directory.CreateDirectory(Path.Join(directory, "target", "below"));
        File.WriteAllText(Path.Join(directory, "file.txt"), "hello");
    }

    [TestCleanup]
    public void DeleteDirectory()
    {
        // The link alone: a recursive delete stops at a junction that leads nowhere.
        if (Directory.Exists(junction))
        {
            Directory.Delete(junction);
        }

        Directory.Delete(directory, recursive: true);
    }

    [TestMethod]
    public void Junction_ToADirectory_HasSizeZeroItsTargetAndTheTargetsFacts()
    {
        string target = Path.Join(directory, "target");
        DirectoryJunction.Create(junction, @"\??\" + target);

        EntryMetadata own = new SystemEntryMetadataReader().Read(junction);
        EntryMetadata? followed = WindowsLink.ReadTarget(junction);

        Assert.AreEqual(EntryKind.Symlink, own.Kind);
        Assert.AreEqual("0", EntrySizeFormatter.FormatSize(own, SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual(target, WindowsLink.ReadText(junction));
        Assert.AreEqual(new SystemEntryMetadataReader().Read(target), followed);
        Assert.IsTrue(SystemLinkTargetMetadataReader.LeadsToDirectory(junction));
    }

    [TestMethod]
    public void Junction_ToADirectoryThatIsGone_IsALinkWithATargetThatLeadsNowhere()
    {
        string target = Path.Join(directory, "gone");
        DirectoryJunction.Create(junction, @"\??\" + target);

        Assert.AreEqual(EntryKind.Symlink, new SystemEntryMetadataReader().Read(junction).Kind);
        Assert.AreEqual(target, WindowsLink.ReadText(junction));
        Assert.IsNull(WindowsLink.ReadTarget(junction));
        Assert.IsTrue(Directory.Exists(junction), "What .NET says, and why it is not asked.");
        Assert.IsFalse(SystemLinkTargetMetadataReader.LeadsToDirectory(junction));
    }

    [TestMethod]
    public void Junction_ToAFile_LeadsToTheFile()
    {
        string target = Path.Join(directory, "file.txt");
        DirectoryJunction.Create(junction, @"\??\" + target);

        Assert.AreEqual(new SystemEntryMetadataReader().Read(target), WindowsLink.ReadTarget(junction));
        Assert.IsFalse(SystemLinkTargetMetadataReader.LeadsToDirectory(junction));
    }

    [TestMethod]
    public void Junction_ToItself_LeadsNowhere()
    {
        DirectoryJunction.Create(junction, @"\??\" + junction);

        Assert.AreEqual(junction, WindowsLink.ReadText(junction));
        Assert.IsNull(WindowsLink.ReadTarget(junction));
    }

    [TestMethod]
    public void Junction_ToARelativePath_IsFollowedFromItsOwnDirectory()
    {
        DirectoryJunction.Create(junction, @".\target");

        Assert.AreEqual(@".\target", WindowsLink.ReadText(junction));
        Assert.AreEqual(EntryKind.Directory, WindowsLink.ReadTarget(junction)?.Kind);
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow(@"\Device\Nope\x")]
    public void Junction_ToATargetWithoutThePrefix_IsReadAsStored(string stored)
    {
        DirectoryJunction.Create(junction, stored);

        Assert.AreEqual(EntryKind.Symlink, new SystemEntryMetadataReader().Read(junction).Kind);
        Assert.AreEqual(stored, WindowsLink.ReadText(junction));
        Assert.IsNull(WindowsLink.ReadTarget(junction));
    }

    [TestMethod]
    public void SymbolicLink_HasItsTarget()
    {
        string link = Path.Join(directory, "link");
        try
        {
            File.CreateSymbolicLink(link, "file.txt");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Inconclusive("This account cannot create symbolic links: " + exception.Message);
        }

        Assert.AreEqual("file.txt", WindowsLink.ReadText(link));
        Assert.AreEqual(5L, WindowsLink.ReadTarget(link)?.Length);
    }

    [TestMethod]
    [DataRow("file.txt")]
    [DataRow("target")]
    [DataRow("missing")]
    public void NoLink_HasNoTarget(string name)
    {
        string path = Path.Join(directory, name);

        Assert.IsNull(WindowsLink.ReadText(path));
        Assert.IsNull(WindowsLink.ReadTarget(path));
        Assert.AreEqual(name == "target", SystemLinkTargetMetadataReader.LeadsToDirectory(path));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(@"\\?\")]
    public void Junction_BelowALongPath_IsRead(string prefix)
    {
        string deep = Path.Join(directory, new string('d', 120), new string('e', 120));
        Directory.CreateDirectory(deep);
        string target = Path.Join(directory, "target");
        DirectoryJunction.Create(@"\\?\" + Path.Join(deep, "j"), @"\??\" + target);

        Assert.AreEqual(target, WindowsLink.ReadText(prefix + Path.Join(deep, "j")));

        Directory.Delete(Path.Join(deep, "j"));
    }

    [TestMethod]
    [DataRow(@"C:\t1", @"\\?\C:\t1", DisplayName = "A drive")]
    [DataRow(@"\\?\UNC\server\share\t1", @"\\?\UNC\server\share\t1", DisplayName = "A share")]
    public void ExtendedPath_TakesThePrefixOnce(string path, string expected) =>
        Assert.AreEqual(expected, WindowsLink.Extended(path));

    [TestMethod]
    public void ExtendedPath_OfAShare_NamesItUnderUnc() =>
        Assert.AreEqual(@"\\?\UNC\server\share\t1", WindowsLink.Extended(@"\\server\share\t1"));

    [TestMethod]
    [DataRow(@"\??\C:\fix\t1", @"C:\fix\t1")]
    [DataRow(@"\??\C:\fix\t1\", @"C:\fix\t1\")]
    [DataRow(@"\??\C:\", @"C:\")]
    [DataRow(@"\??\UNC\server\share\x", @"\\server\share\x")]
    [DataRow(@"\??\" + NoVolume + @"\", @"\\?\" + NoVolume + @"\")]
    [DataRow(@"\??\" + NoVolume + @"\some\dir", @"\\?\" + NoVolume + @"\some\dir")]
    [DataRow(@"\??\C:\fix\t1\..\t1", @"\\?\C:\fix\t1\..\t1")]
    [DataRow(@"\??\C:\a.", @"\\?\C:\a.")]
    [DataRow(@"\??\NUL", @"\\?\NUL")]
    [DataRow("\\??\\C:\\a\0b", "\\\\?\\C:\\a\0b")]
    [DataRow(@"\\?\C:\fix\t1", @"\\?\C:\fix\t1")]
    [DataRow(@"..\t1", @"..\t1")]
    public void Shown_IsTheTargetAsEzaPrintsIt(string stored, string expected) => Assert.AreEqual(expected, WindowsLink.Shown(stored));

    [TestMethod]
    [DataRow(@"\\?\C:\t\..\t1", @"C:\t\..\t1")]
    [DataRow(@"\\?\UNC\server\share\x", @"\\server\share\x")]
    [DataRow(@"\\?\Volume{0a}\x", @"\\?\Volume{0a}\x")]
    [DataRow("x", "x")]
    public void WithoutVerbatimPrefix_DropsItBeforeADriveOrAShare(string path, string expected) =>
        Assert.AreEqual(expected, WindowsLink.WithoutVerbatimPrefix(path));

    // The tag of a file OneDrive keeps in the cloud.
    [TestMethod]
    public void StoredTarget_OfAnotherReparsePoint_IsNull() => Assert.IsNull(WindowsLink.StoredTarget([0x1A, 0x00, 0x00, 0x90, 0, 0, 0, 0, 0, 0, 0, 0]));

    [TestMethod]
    [DataRow(255, "")]
    [DataRow(256, @"\\?\")]
    public void Shown_ALongTarget_KeepsThePrefix(int length, string prefix)
    {
        string target = @"C:\" + new string('a', length - 3);

        Assert.AreEqual(prefix + target, WindowsLink.Shown(@"\??\" + target));
    }
}
