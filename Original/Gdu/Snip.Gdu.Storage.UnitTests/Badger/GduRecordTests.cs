using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage.Badger;

/// <summary>gdu's records, and the trees made of them.</summary>
[TestClass]
public sealed class GduRecordTests
{
    [TestMethod]
    public void ToBytes_EveryField_ReadsBack()
    {
        GduRecordEntry file = new()
        {
            Name = "f",
            Flag = '@',
            Size = 1,
            Usage = 2,
            SharedUsage = 3,
            Modified = new DateTimeOffset(1969, 12, 31, 23, 59, 59, 500, TimeSpan.Zero),
            Inode = 4,
            SymlinkTarget = "to",
        };
        GduRecord record = new()
        {
            Type = "TarDirectory",
            Flag = 'T',
            Size = 5,
            Usage = 6,
            OwnUsage = 7,
            ItemCount = 8,
            Modified = DateTimeOffset.UnixEpoch,
            Device = 9,
            Entries = [file, new GduRecordEntry { Name = "d", IsDirectory = true }, new GduRecordEntry { Name = "empty" }],
        };

        GduRecord read = GduRecord.Parse(record.ToBytes());

        Assert.AreEqual(record with { Entries = read.Entries }, read);
        Assert.AreEqual(file, read.Entries[0]);
        Assert.AreEqual((true, ' ', DateTimeOffset.MinValue), (read.Entries[1].IsDirectory, read.Entries[1].Flag, read.Entries[1].Modified));
        Assert.AreEqual(DateTimeOffset.MinValue, read.Entries[2].Modified);
        Assert.AreEqual(2, read.Format);
    }

    [TestMethod]
    public void Parse_NothingAndNumbersOutOfRange_AreHeldWithinRange()
    {
        GduRecord empty = GduRecord.Parse(Array.Empty<byte>());

        // A time of far too many seconds and nanoseconds, and a flag that is no character.
        List<byte> message = [];
        ProtoMessage.WriteNumber(message, 3, 0x110000);
        ProtoMessage.WriteNumber(message, 8, long.MaxValue);
        ProtoMessage.WriteNumber(message, 9, int.MaxValue);
        GduRecord odd = GduRecord.Parse(message.ToArray());

        Assert.AreEqual((0L, ' ', DateTimeOffset.MinValue), (empty.Format, empty.Flag, empty.Modified));
        Assert.AreEqual(' ', odd.Flag);
        Assert.AreEqual(9999, odd.Modified.Year);
    }

    [TestMethod]
    public void Build_Records_MakeTheTreeInListingOrder()
    {
        GduRecord root = new()
        {
            Flag = ' ',
            Size = 30,
            Usage = 40,
            ItemCount = 4,
            Entries =
            [
                new GduRecordEntry { Name = "z", Size = 1, Inode = 5 },
                new GduRecordEntry { Name = "a", IsDirectory = true },
                new GduRecordEntry { Name = "l", Flag = '@', SymlinkTarget = "z", SharedUsage = 2 },
            ],
        };
        GduRecord archive = new() { Type = "ZipDirectory", Flag = 'Z', Size = 9 };

        DiskDirectory tree = new GduRecordTree('/').Build(root, "/", path => path == "/a" ? archive : null);

        CollectionAssert.AreEqual(new[] { "l", "z", "a" }, tree.Children.Select(child => child.Name).ToArray());
        DiskFile link = (DiskFile)tree.Children[0];
        Assert.AreEqual((false, "z", 2L, "/l"), (link.IsRegular, link.SymlinkTarget, link.SharedUsage, link.FullPath));
        Assert.AreEqual(5UL, ((DiskFile)tree.Children[1]).Inode);
        DiskDirectory child = (DiskDirectory)tree.Children[2];
        Assert.AreEqual((true, true, 9L), (child.KeepsTotals, child.IsOfArchive, child.ApparentSize));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    [DataRow("..")]
    [DataRow("a/b")]
    [DataRow("a\\b")]
    public void Build_NameNoDirectoryCanHold_IsCorrupt(string name)
    {
        GduRecord root = new() { Entries = [new GduRecordEntry { Name = name, IsDirectory = true }] };

        Assert.ThrowsExactly<BadgerCorruptException>(() => new GduRecordTree('\\').Build(root, "r", _ => new GduRecord()));
    }

    [TestMethod]
    public void Build_NameTwiceOrDirectoryWithoutRecord_IsCorrupt()
    {
        GduRecord twice = new() { Entries = [new GduRecordEntry { Name = "a" }, new GduRecordEntry { Name = "a", IsDirectory = true }] };
        GduRecord missing = new() { Entries = [new GduRecordEntry { Name = "a", IsDirectory = true }] };

        Assert.ThrowsExactly<BadgerCorruptException>(() => new GduRecordTree('/').Build(twice, "r", _ => new GduRecord()));
        Assert.AreEqual("the database holds no analysis of r/a", Assert.ThrowsExactly<BadgerCorruptException>(() => new GduRecordTree('/').Build(missing, "r", _ => null)).Message);
    }

    [TestMethod]
    public void Records_Tree_NamesEachDirectoryByItsPath()
    {
        DiskDirectory root = new("/r", new ScanEntry("r", "/r", ScanEntryKind.Directory, 0, 4, DateTimeOffset.UnixEpoch) { Device = 3 });
        DiskDirectory sub = new("d", new ScanEntry("d", "/r/d", ScanEntryKind.Directory, 0, 0, DateTimeOffset.MinValue)) { Flag = 'T' };
        DiskDirectory zip = new("e", new ScanEntry("e", "/r/e", ScanEntryKind.Directory, 0, 0, DateTimeOffset.MinValue)) { Flag = 'Z' };
        sub.Add(new DiskFile("h", new ScanEntry("h", "/r/d/h", ScanEntryKind.RegularFile, 1, 1, DateTimeOffset.MinValue) { Inode = 8, LinkCount = 2 }));
        root.Add(sub);
        root.Add(zip);

        Dictionary<string, GduRecord> records = new GduRecordTree('/').Records(root, "/r")
            .ToDictionary(pair => System.Text.Encoding.UTF8.GetString(pair.Key), pair => GduRecord.Parse(pair.Value));

        CollectionAssert.AreEquivalent(new[] { "/r", "/r/d", "/r/e" }, records.Keys);
        Assert.AreEqual((4L, 3UL), (records["/r"].OwnUsage, records["/r"].Device));
        Assert.AreEqual(("TarDirectory", "ZipDirectory", string.Empty), (records["/r/d"].Type, records["/r/e"].Type, records["/r"].Type));
        Assert.AreEqual(8UL, records["/r/d"].Entries[0].Inode);
    }
}
