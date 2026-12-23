using Snip.Eza.Metadata;

namespace Snip.Eza.Sorting.UnitTests;

[TestClass]
public sealed class EzaEntrySorterTests
{
    [TestMethod]
    [DataRow(SortField.Name, false, DirectoryGrouping.None, "9.txt 10.txt a.txt B.TXT big.bin c.Txt dir.d Makefile src z.tar.gz Zed")]
    [DataRow(SortField.NameCaseSensitive, false, DirectoryGrouping.None, "9.txt 10.txt B.TXT Makefile Zed a.txt big.bin c.Txt dir.d src z.tar.gz")]
    [DataRow(SortField.Size, false, DirectoryGrouping.None, "dir.d src Zed 10.txt 9.txt c.Txt Makefile z.tar.gz a.txt B.TXT big.bin")]
    [DataRow(SortField.Extension, false, DirectoryGrouping.None, "dir.d Makefile src Zed big.bin z.tar.gz 9.txt 10.txt a.txt B.TXT c.Txt")]
    [DataRow(SortField.ExtensionCaseSensitive, false, DirectoryGrouping.None, "Makefile Zed dir.d src big.bin z.tar.gz 9.txt 10.txt B.TXT a.txt c.Txt")]
    [DataRow(SortField.Type, false, DirectoryGrouping.None, "Zed dir.d src 9.txt 10.txt B.TXT Makefile a.txt big.bin c.Txt z.tar.gz")]
    [DataRow(SortField.None, false, DirectoryGrouping.None, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d Makefile src z.tar.gz Zed")]
    [DataRow(SortField.None, true, DirectoryGrouping.None, "10.txt 9.txt a.txt B.TXT big.bin c.Txt dir.d Makefile src z.tar.gz Zed")]
    [DataRow(SortField.Name, true, DirectoryGrouping.None, "Zed z.tar.gz src Makefile dir.d c.Txt big.bin B.TXT a.txt 10.txt 9.txt")]
    [DataRow(SortField.NameCaseSensitive, true, DirectoryGrouping.None, "z.tar.gz src dir.d c.Txt big.bin a.txt Zed Makefile B.TXT 10.txt 9.txt")]
    [DataRow(SortField.Name, false, DirectoryGrouping.First, "dir.d src Zed 9.txt 10.txt a.txt B.TXT big.bin c.Txt Makefile z.tar.gz")]
    [DataRow(SortField.Name, false, DirectoryGrouping.Last, "9.txt 10.txt a.txt B.TXT big.bin c.Txt Makefile z.tar.gz dir.d src Zed")]
    [DataRow(SortField.Size, true, DirectoryGrouping.First, "dir.d src Zed big.bin a.txt B.TXT 10.txt 9.txt c.Txt Makefile z.tar.gz")]
    public void Sort_OrdersTheMeasuredDirectoryAsEzaDoes(SortField field, bool reverse, DirectoryGrouping grouping, string expected)
    {
        EzaSortOptions options = new() { Field = field, Reverse = reverse, Grouping = grouping };

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(Fixture.Plain(), options);

        Assert.AreEqual(expected, Fixture.Names(sorted));
    }

    [TestMethod]
    [DataRow(SortField.Type, DirectoryGrouping.None, ". .. .hid Zed dir.d g src .a.txt .dot 9.txt 10.txt B.TXT Makefile _und a.txt big.bin c.Txt hidattr z.tar.gz dlnk lnk")]
    [DataRow(SortField.Extension, DirectoryGrouping.None, ". .. .hid _und dir.d dlnk g hidattr lnk Makefile src Zed big.bin .dot z.tar.gz .a.txt 9.txt 10.txt a.txt B.TXT c.Txt")]
    [DataRow(SortField.Name, DirectoryGrouping.First, ". .. .hid dir.d dlnk g src Zed .a.txt .dot 9.txt 10.txt _und a.txt B.TXT big.bin c.Txt hidattr lnk Makefile z.tar.gz")]
    [DataRow(SortField.Name, DirectoryGrouping.None, ". .. .a.txt .dot .hid 9.txt 10.txt _und a.txt B.TXT big.bin c.Txt dir.d dlnk g hidattr lnk Makefile src z.tar.gz Zed")]
    [DataRow(SortField.NameIgnoringLeadingDot, DirectoryGrouping.None, ". .. 9.txt 10.txt _und .a.txt a.txt B.TXT big.bin c.Txt dir.d dlnk .dot g .hid hidattr lnk Makefile src z.tar.gz Zed")]
    [DataRow(SortField.NameCaseSensitiveIgnoringLeadingDot, DirectoryGrouping.None, ". .. 9.txt 10.txt B.TXT Makefile Zed _und .a.txt a.txt big.bin c.Txt dir.d dlnk .dot g .hid hidattr lnk src z.tar.gz")]
    [DataRow(SortField.NameCaseSensitive, DirectoryGrouping.None, ". .. .a.txt .dot .hid 9.txt 10.txt B.TXT Makefile Zed _und a.txt big.bin c.Txt dir.d dlnk g hidattr lnk src z.tar.gz")]
    public void Sort_OrdersHiddenEntriesAndLinksAsEzaDoes(SortField field, DirectoryGrouping grouping, string expected)
    {
        EzaSortOptions options = new() { Field = field, Grouping = grouping };

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(Fixture.WithHidden(), options);

        Assert.AreEqual(expected, Fixture.Names(sorted));
    }

    [TestMethod]
    public void Sort_ByName_PutsNumbersInNaturalOrderAndSkipsSpaces()
    {
        EzaEntry[] entries = [.. "a 2|a001|a01|a1|a10|a1a|a1b|a2|ab-c|abc|ab_c|b|x09y1|x9y10|x9y9|ä|é".Split('|').Select(name => Fixture.File(name))];

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(entries, new EzaSortOptions());

        Assert.AreEqual("a001 a01 a1 a1a a1b a 2 a2 a10 ab-c ab_c abc b x09y1 x9y9 x9y10 ä é", Fixture.Names(sorted));
    }

    [TestMethod]
    [DataRow(SortField.Modified, "none old mid mid2 new")]
    [DataRow(SortField.Age, "new mid mid2 old none")]
    public void Sort_ByModification_KeepsTiesInDirectoryOrder(SortField field, string expected)
    {
        DateTimeOffset start = new(2026, 12, 17, 5, 0, 0, TimeSpan.Zero);
        EzaEntry[] entries =
        [
            Stamped("mid", modified: start.AddMinutes(1)),
            Stamped("new", modified: start.AddMinutes(2)),
            Stamped("none", modified: null),
            Stamped("old", modified: start),
            Stamped("mid2", modified: start.AddMinutes(1)),
        ];

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(entries, new EzaSortOptions { Field = field });

        Assert.AreEqual(expected, Fixture.Names(sorted));
    }

    [TestMethod]
    [DataRow(SortField.Changed)]
    [DataRow(SortField.Accessed)]
    [DataRow(SortField.Created)]
    public void Sort_ByOtherTimestamps_UsesThatTimestamp(SortField field)
    {
        DateTimeOffset start = new(2026, 12, 17, 5, 0, 0, TimeSpan.Zero);
        EzaEntry later = Fixture.File("a") with { Metadata = Times(start.AddHours(1)) };
        EzaEntry earlier = Fixture.File("b") with { Metadata = Times(start) };

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort([later, earlier], new EzaSortOptions { Field = field });

        Assert.AreEqual("b a", Fixture.Names(sorted));
    }

    [TestMethod]
    public void Sort_ByInode_PutsTheLowestFirstAndAMissingInodeAsZero()
    {
        EzaEntry high = Fixture.File("high") with { Metadata = new EntryMetadata(EntryKind.File, 1) { Inode = 9 } };
        EzaEntry low = Fixture.File("low") with { Metadata = new EntryMetadata(EntryKind.File, 1) { Inode = 3 } };
        EzaEntry missing = Fixture.File("missing");

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort([high, low, missing], new EzaSortOptions { Field = SortField.Inode });

        Assert.AreEqual("missing low high", Fixture.Names(sorted));
    }

    [TestMethod]
    [DataRow(false, "low z a high")]
    [DataRow(true, "high z a low")]
    public void Sort_ByInode_KeepsHardLinksInDirectoryOrderEvenReversed(bool reverse, string expected)
    {
        EzaEntry[] entries = [WithInode("high", 9), WithInode("z", 5), WithInode("a", 5), WithInode("low", 3)];

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(entries, new EzaSortOptions { Field = SortField.Inode, Reverse = reverse });

        Assert.AreEqual(expected, Fixture.Names(sorted));

        static EzaEntry WithInode(string name, ulong inode) =>
            Fixture.File(name) with { Metadata = new EntryMetadata(EntryKind.File, 1) { Inode = inode } };
    }

    [TestMethod]
    public void Sort_ByType_PutsOtherKindsAfterLinks()
    {
        EzaEntry[] entries =
        [
            new("block", new EntryMetadata(EntryKind.BlockDevice, 0)),
            new("char", new EntryMetadata(EntryKind.CharacterDevice, 0)),
            new("socket", new EntryMetadata(EntryKind.Socket, 0)),
            new("pipe", new EntryMetadata(EntryKind.Pipe, 0)),
            Fixture.Link("link", toDirectory: false),
        ];

        IReadOnlyList<EzaEntry> sorted = EzaEntrySorter.Sort(entries, new EzaSortOptions { Field = SortField.Type });

        Assert.AreEqual("link pipe socket char block", Fixture.Names(sorted));
    }

    [TestMethod]
    [DataRow("a.txt", "txt")]
    [DataRow(".dot", "dot")]
    [DataRow("z.tar.gz", "gz")]
    [DataRow("Makefile", null)]
    public void ExtensionOf_IsTheTextAfterTheLastDot(string name, string? expected) =>
        Assert.AreEqual(expected, EzaEntrySorter.ExtensionOf(Fixture.File(name)));

    [TestMethod]
    public void ExtensionOf_ADirectory_IsNull() =>
        Assert.IsNull(EzaEntrySorter.ExtensionOf(Fixture.Directory("dir.d")));

    private static EzaEntry Stamped(string name, DateTimeOffset? modified) =>
        new(name, new EntryMetadata(EntryKind.File, 1) { Modified = modified });

    private static EntryMetadata Times(DateTimeOffset value) =>
        new(EntryKind.File, 1) { Changed = value, Accessed = value, Created = value };
}
