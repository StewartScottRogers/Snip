using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting.UnitTests;

/// <summary>Builds entries like the directories eza 0.23.5 was measured on, in the order Windows gave them.</summary>
internal static class Fixture
{
    public static EzaEntry File(string name, long length = 1) => new(name, new EntryMetadata(EntryKind.File, length));

    public static EzaEntry Directory(string name, long length = 0) => new(name, new EntryMetadata(EntryKind.Directory, length));

    public static EzaEntry Link(string name, bool toDirectory) =>
        new(name, new EntryMetadata(EntryKind.Symlink, 0)) { LinksToDirectory = toDirectory };

    /// <summary>The measured directory without hidden entries, in directory order.</summary>
    public static EzaEntry[] Plain() =>
    [
        File("10.txt"), File("9.txt"), File("a.txt", 2), File("B.TXT", 2), File("big.bin", 7), File("c.Txt"),
        Directory("dir.d"), File("Makefile"), Directory("src"), File("z.tar.gz"), Directory("Zed"),
    ];

    /// <summary>The measured directory with hidden entries, links, <c>.</c> and <c>..</c>, in directory order.</summary>
    public static EzaEntry[] WithHidden() =>
    [
        Directory("."), Directory(".."), File(".a.txt"), File(".dot"), Directory(".hid"), File("10.txt"), File("9.txt"),
        File("a.txt"), File("B.TXT"), File("big.bin"), File("c.Txt"), Directory("dir.d"), Link("dlnk", toDirectory: true),
        Directory("g"), HiddenFile("hidattr"), Link("lnk", toDirectory: false), File("Makefile"), Directory("src"),
        File("z.tar.gz"), Directory("Zed"), File("_und"),
    ];

    public static EzaEntry HiddenFile(string name) =>
        new(name, new EntryMetadata(EntryKind.File, 1) { WindowsAttributes = FileAttributes.Hidden });

    public static string Names(IEnumerable<EzaEntry> entries) => string.Join(" ", entries.Select(entry => entry.Name));
}
