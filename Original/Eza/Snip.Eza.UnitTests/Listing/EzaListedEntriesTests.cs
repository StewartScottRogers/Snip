using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;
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

        ListedEntry listed = Entries().Create(entry, path);

        Assert.AreEqual(EntryKind.Symlink, listed.Name.Kind);
        Assert.AreEqual(EntryKind.Directory, listed.Name.IconKind);
    }

    [TestMethod]
    public void Create_LinkToAFile_KeepsTheLinkIcon()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("link", new EntryMetadata(EntryKind.Symlink, 0));

        ListedEntry listed = Entries().Create(entry, path);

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

        ListedEntry listed = Entries().Create(entry, path);

        Assert.AreEqual(executable, listed.Name.IsExecutable);
    }

    [TestMethod]
    public void Create_DirectoryWithUnixMode_IsNotExecutable()
    {
        using EzaFixture fixture = new();
        string path = fixture.PathOf("a.txt");
        EzaEntry entry = new("dir", new EntryMetadata(EntryKind.Directory, 0) { UnixMode = UnixFileMode.UserExecute });

        ListedEntry listed = Entries().Create(entry, path);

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

        ListedEntry listed = Entries(Linked, windows).Create(entry, path);

        Assert.EndsWith("a.txt", listed.Name.AbsolutePath);
        Assert.AreEqual(prefix + "real:" + path, listed.Name.ResolvedPath);
    }

    [TestMethod]
    public void Create_PathThatIsNotUtf8OffWindows_HasNoPrintedPathButItsName()
    {
        using EzaFixture fixture = new();
        EzaEntry entry = new("l\uFFFD", new EntryMetadata(EntryKind.Symlink, 1)) { NameInDirectory = "l\uDCFF" };

        EntryName name = Entries(Linked).Create(entry, fixture.PathOf("l\uDCFF")).Name;
        EntryName onWindows = Entries(Linked, windows: true).Create(entry, fixture.PathOf("l\uDCFF")).Name;

        Assert.AreEqual(("l\uFFFD", null, "to l\uFFFD"), (name.AbsolutePath, name.ResolvedPath, name.LinkTarget?.Path));
        Assert.EndsWith("l\uDCFF", onWindows.AbsolutePath);
        Assert.AreEqual("to l\uDCFF", onWindows.LinkTarget?.Path);
    }

    [TestMethod]
    [DataRow(AbsoluteMode.Off, false)]
    [DataRow(AbsoluteMode.On, false)]
    [DataRow(AbsoluteMode.Follow, true)]
    public void Create_PathWithoutAHyperlink_IsResolvedOnlyForAbsoluteFollow(AbsoluteMode mode, bool resolved)
    {
        EzaEntry entry = new("a.txt", new EntryMetadata(EntryKind.File, 1));

        ListedEntry listed = Entries(NameSettings.Default with { Absolute = mode }).Create(entry, "a.txt");

        Assert.AreEqual(resolved, listed.Name.ResolvedPath is not null);
    }

    // Measured: "eza -1d --absolute=follow broken ./broken" prints "broken -> nope" and "/h/a/broken -> nope".
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Create_BrokenLink_ResolvesItsDirectoryAloneAndABareNameToNothing(bool shownByTarget)
    {
        EntryMetadata link = new(EntryKind.Symlink, 0);
        EzaEntry entry = new("broken", shownByTarget ? link.ShownByTarget(null) : link);
        EzaListedEntries entries = Entries(Linked, showsLinkTargets: !shownByTarget);

        string? listed = entries.Create(entry, Path.Join(".", "broken")).Name.ResolvedPath;
        string? bare = entries.Create(entry, "broken").Name.ResolvedPath;

        Assert.AreEqual(Path.Join("real:" + Path.GetFullPath("."), "broken"), listed);
        Assert.IsNull(bare);
    }

    [TestMethod]
    [DataRow("tool", true)]
    [DataRow("page", false)]
    public void Create_LinkThatResolves_HoldsItsStoredTargetAndWhatItLeadsTo(string name, bool executable)
    {
        ListedEntry listed = Entries().Create(new EzaEntry(name, new EntryMetadata(EntryKind.Symlink, 0)), name);

        Assert.AreEqual(new LinkTarget("to " + name, EntryKind.File, IsBroken: false) { IsExecutable = executable }, listed.Name.LinkTarget);
    }

    [TestMethod]
    public void Create_EntryWithoutATargetToShow_HoldsNone()
    {
        EntryMetadata link = new(EntryKind.Symlink, 0);

        Assert.IsNull(Entries().Create(new EzaEntry("unreadable", link), "unreadable").Name.LinkTarget);
        Assert.IsNull(Entries().Create(new EzaEntry("tool", link with { Kind = EntryKind.File }), "tool").Name.LinkTarget);
        Assert.IsNull(Entries(showsLinkTargets: false).Create(new EzaEntry("tool", link), "tool").Name.LinkTarget);
    }

    [TestMethod]
    [DataRow("empty", true)]
    [DataRow("src", false)]
    [DataRow("gone", false)]
    public void Create_DirectoryWithIcons_IsEmptyOnlyWhenReadAndFoundEmpty(string name, bool empty)
    {
        using EzaFixture fixture = new();
        EzaEntry entry = new(name, new EntryMetadata(EntryKind.Directory, 0));

        ListedEntry listed = Entries(NameSettings.Default with { ShowIcons = true }).Create(entry, fixture.PathOf(name));

        Assert.AreEqual(empty, listed.Name.IsEmptyDirectory);
    }

    private static NameSettings Linked => NameSettings.Default with { Hyperlink = true };

    private static EzaListedEntries Entries(NameSettings? names = null, bool windows = false, bool showsLinkTargets = true) =>
        new(names ?? NameSettings.Default, showsLinkTargets, new NamedLinkTargets(), path => "real:" + path, windows);

    /// <summary>Every link stores <c>to NAME</c>: <c>tool</c> leads to an executable, <c>page</c> to a plain file, <c>unreadable</c> cannot be read and the rest are broken.</summary>
    private sealed class NamedLinkTargets : ILinkTargetMetadataReader
    {
        public EntryMetadata? Read(string linkPath) => Path.GetFileName(linkPath) switch
        {
            "tool" => new EntryMetadata(EntryKind.File, 1) { UnixMode = UnixFileMode.UserExecute },
            "page" => new EntryMetadata(EntryKind.File, 1) { UnixMode = UnixFileMode.UserRead },
            _ => null,
        };

        public string? ReadText(string linkPath) => Path.GetFileName(linkPath) == "unreadable" ? null : "to " + Path.GetFileName(linkPath);
    }
}
