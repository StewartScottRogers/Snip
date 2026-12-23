using Snip.Eza.Metadata;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Sorting;

namespace Snip.Eza.Listing;

[TestClass]
public sealed class EzaListedEntriesTests
{
    [TestMethod]
    public void Create_LinkToADirectory_TakesTheDirectoryIcon()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("link", new EntryMetadata(EntryKind.Symlink, 0)) { LinksToDirectory = true };

        ListedEntry listed = new EzaListedEntries(NameSettings.Default, windows: false).Create(entry, path, "link");

        Assert.AreEqual(EntryKind.Symlink, listed.Name.Kind);
        Assert.AreEqual(EntryKind.Directory, listed.Name.IconKind);
    }

    [TestMethod]
    public void Create_LinkToAFile_KeepsTheLinkIcon()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("link", new EntryMetadata(EntryKind.Symlink, 0));

        ListedEntry listed = new EzaListedEntries(NameSettings.Default, windows: false).Create(entry, path, "link");

        Assert.AreEqual(EntryKind.Symlink, listed.Name.IconKind);
    }

    [TestMethod]
    [DataRow(UnixFileMode.UserRead | UnixFileMode.UserExecute, true)]
    [DataRow(UnixFileMode.UserRead | UnixFileMode.OtherExecute, false)]
    public void Create_UnixFile_IsExecutableByItsUserExecuteBit(UnixFileMode mode, bool executable)
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("tool", new EntryMetadata(EntryKind.File, 1) { UnixMode = mode });

        ListedEntry listed = new EzaListedEntries(NameSettings.Default, windows: false).Create(entry, path, "tool");

        Assert.AreEqual(executable, listed.Name.IsExecutable);
    }

    [TestMethod]
    public void Create_DirectoryWithUnixMode_IsNotExecutable()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("dir", new EntryMetadata(EntryKind.Directory, 0) { UnixMode = UnixFileMode.UserExecute });

        ListedEntry listed = new EzaListedEntries(NameSettings.Default, windows: false).Create(entry, path, "dir");

        Assert.IsFalse(listed.Name.IsExecutable);
    }

    [TestMethod]
    [DataRow(true, @"\\?\")]
    [DataRow(false, "")]
    public void Create_ResolvedPath_CarriesWindowsExtendedPrefixOnWindowsOnly(bool windows, string prefix)
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("a.txt", new EntryMetadata(EntryKind.File, 1));

        ListedEntry listed = new EzaListedEntries(NameSettings.Default, windows).Create(entry, path, "a.txt");

        Assert.AreEqual(path, listed.Name.AbsolutePath);
        Assert.AreEqual(prefix + path, listed.Name.ResolvedPath);
    }

    [TestMethod]
    [DataRow("empty", true)]
    [DataRow("src", false)]
    [DataRow("gone", false)]
    public void Create_DirectoryWithIcons_IsEmptyOnlyWhenReadAndFoundEmpty(string name, bool empty)
    {
        using EzaFixture fixture = new();
        EzaEntry entry = new(name, new EntryMetadata(EntryKind.Directory, 0));

        ListedEntry listed = new EzaListedEntries(NameSettings.Default with { ShowIcons = true }, windows: false).Create(entry, fixture.PathOf(name), name);

        Assert.AreEqual(empty, listed.Name.IsEmptyDirectory);
    }
}
