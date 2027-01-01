using System.Text;
using Snip.Gdu.Scanner;
using Snip.SideEffects;
using static Snip.Gdu.Storage.Badger.BadgerFileBuilder;

namespace Snip.Gdu.Storage.Badger;

/// <summary>A database's manifest, tables and logs, as files in a temporary directory.</summary>
[TestClass]
public sealed class BadgerDatabaseTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-badger-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Get_Tables_GivesTheNewestVersionOfEachKey(bool compressed)
    {
        ulong snappy = compressed ? 1UL : 0;
        Put("MANIFEST", Manifest((1, 0, snappy, 0), (2, 0, snappy, 0), (7, 0, 0, 0), (7, 1, 0, 0)));
        Put("000001.sst", Table(compressed, [(Versioned("/a", 1), 0, "old"u8.ToArray()), (Versioned("/ab", 1), 0, "kept"u8.ToArray())]));
        Put("000002.sst", Table(
            compressed,
            [(Versioned("/a", 5), 0, "new"u8.ToArray())],
            [(Versioned("/b", 2), 0, "b"u8.ToArray()), (Versioned("/c", 3), BadgerEntry.Deleted, [])]));

        BadgerDatabaseReader database = Open();

        Assert.AreEqual(("new", "kept", "b"), (Text(database, "/a"), Text(database, "/ab"), Text(database, "/b")));
        Assert.IsNull(Text(database, "/c"));
        Assert.IsNull(Text(database, "/d"));
        Assert.AreEqual(5UL, database.MaxVersion);
    }

    [TestMethod]
    public void Get_Logs_AreReadInTheOrderOfTheirNumbersAfterTheTables()
    {
        Put("MANIFEST", Manifest((1, 0, 0, 0)));
        Put("000001.sst", Table(false, [(Versioned("/a", 1), 0, "table"u8.ToArray())]));
        Put("00010.mem", Log((Versioned("/a", 1), 0, "later"u8.ToArray())));
        Put("00002.mem", [.. Log((Versioned("/a", 1), 0, "earlier"u8.ToArray())), .. new byte[64]]);

        Assert.AreEqual("later", Text(Open(), "/a"));
    }

    [TestMethod]
    public void Get_Transactions_CountOnlyOnceTheyAreEnded()
    {
        const byte In = BadgerEntry.InTransaction;
        const byte End = BadgerEntry.EndsTransaction;
        Put("MANIFEST", BadgerManifest.Empty());
        Put("00001.mem", Log(
            (Versioned("/a", 3), In, "a"u8.ToArray()),
            (Versioned("!txn", 3), End, "3"u8.ToArray()),
            (Versioned("/b", 4), In, "b"u8.ToArray())));
        Put("00002.mem", Log((Versioned("/c", 5), In, "c"u8.ToArray()), (Versioned("/d", 6), In, "d"u8.ToArray())));
        Put("00003.mem", Log((Versioned("/e", 7), In, "e"u8.ToArray()), (Versioned("!txn", 7), End, "8"u8.ToArray())));
        Put("00004.mem", Log((Versioned("/f", 8), In, "f"u8.ToArray()), (Versioned("/g", 8), 0, "g"u8.ToArray())));
        Put("00005.mem", Log((Versioned("!txn", 9), End, "9"u8.ToArray()), (Versioned("/h", 9), 0, "h"u8.ToArray())));

        BadgerDatabaseReader database = Open();

        Assert.AreEqual("a", Text(database, "/a"));
        foreach (string key in (string[])["/b", "/c", "/d", "/e", "/f", "/g", "/h"])
        {
            Assert.IsNull(Text(database, key), key);
        }
    }

    [TestMethod]
    [DataRow(new byte[] { }, DisplayName = "nothing left")]
    [DataRow(new byte[] { 0, 0 }, DisplayName = "no lengths")]
    [DataRow(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 }, DisplayName = "no key")]
    [DataRow(new byte[] { 0, 0, 1 }, DisplayName = "no value length")]
    [DataRow(new byte[] { 0, 0, 1, 1 }, DisplayName = "no expiry")]
    [DataRow(new byte[] { 0, 0, 9, 9, 0, 1, 2, 3, 4 }, DisplayName = "cut short")]
    [DataRow(new byte[] { 0, 0, 1, 0, 0, 1, 9, 9, 9, 9 }, DisplayName = "a wrong checksum")]
    public void Get_LogEnd_IsWhereTheNextEntryIsNotWhole(byte[] tail)
    {
        Put("MANIFEST", BadgerManifest.Empty());
        Put("00001.mem", [.. Log((Versioned("/a", 1), 0, "a"u8.ToArray())), .. tail]);

        Assert.AreEqual("a", Text(Open(), "/a"));
    }

    [TestMethod]
    public void Append_LargeValuesAndMoreThanOneLog_ReadBack()
    {
        Put("MANIFEST", BadgerManifest.Empty());
        byte[] large = [.. Enumerable.Range(0, (1 << 20) + 1).Select(number => (byte)number)];
        byte[] small = new byte[1 << 20];

        Assert.IsNull(Append(1, ("/large", large), ("/1", small), ("/2", small), ("/3", small), ("/4", small), ("/5", small)));
        Assert.IsNull(Append(2, ("/1", [7])));

        BadgerDatabaseReader database = Open();
        CollectionAssert.AreEqual(large, database.Get("/large"u8)!.Value.ToArray());
        CollectionAssert.AreEqual(new byte[] { 7 }, database.Get("/1"u8)!.Value.ToArray());
        CollectionAssert.AreEquivalent(new[] { "00001.mem", "00002.mem", "00003.mem", "000001.vlog", "MANIFEST" }, Names());
    }

    [TestMethod]
    public void Append_KeyTooLongForBadger_WritesNothing()
    {
        Assert.AreEqual("Key with size 65001 exceeded 65000 limit", Append(1, (new string('k', 65001), [1])));
        Assert.IsEmpty(Names());
    }

    [TestMethod]
    public void Append_DirectoryGone_SaysWhy()
    {
        Assert.IsNotNull(BadgerDatabaseWriter.Append(Path.Join(_directory, "gone"), [], 1, [("/a"u8.ToArray(), [1])]));
    }

    [TestMethod]
    public void Append_SideEffectsRefused_WritesNothing()
    {
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => Append(1, ("/a", [1])));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => BadgerDatabaseWriter.CreateFile(Path.Join(_directory, "MANIFEST"), []));
        Assert.IsEmpty(Names());
    }

    [TestMethod]
    [DataRow("manifest has bad magic", new byte[] { 1, 2 })]
    [DataRow("manifest has bad magic", new byte[] { 1, 2, 3, 4, 0, 0, 0, 8 })]
    [DataRow("cannot open DB because the external magic number doesn't match, expected: 0, version present in manifest: 3", new byte[] { 0x42, 0x64, 0x67, 0x72, 0, 3, 0, 8 })]
    [DataRow("manifest has checksum mismatch", new byte[] { 0x42, 0x64, 0x67, 0x72, 0, 0, 0, 8, 0, 0, 0, 1, 0, 0, 0, 0, 5 })]
    public void Open_DamagedManifest_SaysWhy(string expected, byte[] manifest)
    {
        Put("MANIFEST", manifest);

        Assert.AreEqual(expected, Assert.ThrowsExactly<BadgerCorruptException>(Open).Message);
    }

    [TestMethod]
    public void Open_ManifestCutShort_ListsWhatCameBefore()
    {
        Put("MANIFEST", [.. BadgerManifest.Empty(), 0, 0, 0, 9, 0, 0, 0, 0, 1]);

        Assert.IsNull(Text(Open(), "/a"));
    }

    [TestMethod]
    [DataRow(0UL, 2UL, 0UL, DisplayName = "zstd")]
    [DataRow(0UL, 0UL, 4UL, DisplayName = "encrypted")]
    public void Open_TableGduDoesNotMake_IsCorrupt(ulong operation, ulong compression, ulong keyId)
    {
        Put("MANIFEST", Manifest((1, operation, compression, keyId)));

        Assert.ThrowsExactly<BadgerCorruptException>(Open);
    }

    [TestMethod]
    public void Open_TableListedTwiceOrMissing_IsCorrupt()
    {
        Put("MANIFEST", Manifest((1, 0, 0, 0), (1, 0, 0, 0)));
        Assert.AreEqual("MANIFEST invalid, table 1 exists", Assert.ThrowsExactly<BadgerCorruptException>(Open).Message);

        Put("MANIFEST", Manifest((1, 0, 0, 0)));
        Assert.AreEqual("file does not exist: 000001.sst", Assert.ThrowsExactly<BadgerCorruptException>(Open).Message);
    }

    [TestMethod]
    [DataRow(new byte[] { 1, 0, 0, 0, 0, 0, 0, 0 }, DisplayName = "an encrypted log")]
    [DataRow(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0 }, DisplayName = "a key too short for a version")]
    public void Open_DamagedLog_IsCorrupt(byte[] start)
    {
        Put("MANIFEST", BadgerManifest.Empty());
        Put("00001.mem", [.. start, .. new byte[12], .. BadgerLog.Encode("short"u8, 0, [])]);

        Assert.ThrowsExactly<BadgerCorruptException>(Open);
    }

    [TestMethod]
    [DataRow("x.mem")]
    [DataRow("99999999999999999999.mem")]
    [DataRow("mem")]
    public void NumberOf_NoNumber_IsCorrupt(string name) => Assert.ThrowsExactly<BadgerCorruptException>(() => BadgerDatabaseReader.NumberOf(name));

    [TestMethod]
    public void Open_FileLargerThanBadgerMakes_IsCorrupt()
    {
        ScanEntry huge = new("MANIFEST", "MANIFEST", ScanEntryKind.RegularFile, long.MaxValue, 0, DateTimeOffset.UnixEpoch);

        Assert.ThrowsExactly<BadgerCorruptException>(() => BadgerDatabaseReader.Open(_directory, [huge]));
    }

    [TestMethod]
    [DataRow(new byte[] { 1 }, DisplayName = "a short pointer")]
    [DataRow(new byte[] { 9, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 }, DisplayName = "no such log")]
    [DataRow(new byte[] { 1, 0, 0, 0, 99, 0, 0, 0, 20, 0, 0, 0 }, DisplayName = "past the end")]
    [DataRow(new byte[] { 1, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0 }, DisplayName = "no entry")]
    public void Get_DamagedValuePointer_IsCorrupt(byte[] pointer)
    {
        Put("MANIFEST", BadgerManifest.Empty());
        Put("000001.vlog", new byte[24]);
        Put("00001.mem", Log((Versioned("/a", 1), BadgerEntry.ValuePointer, pointer)));
        BadgerDatabaseReader database = Open();

        Assert.ThrowsExactly<BadgerCorruptException>(() => database.Get("/a"u8));
    }

    [TestMethod]
    public void Read_TableWithAnyByteChanged_ReadsOrIsCorrupt()
    {
        byte[] table = Table(true, [(Versioned("/a", 1), 0, "a"u8.ToArray()), (Versioned("/ab", 1), 0, "b"u8.ToArray())]);
        foreach (byte[] changed in Changed(table).Concat(Changed(Table(false, [(Versioned("/a", 1), 0, [])]))))
        {
            try
            {
                _ = BadgerTable.Read(changed, changed.Length == table.Length, new BadgerBudget(10000)).Count();
            }
            catch (BadgerCorruptException)
            {
                // Refused, which is all that is asked.
            }
        }
    }

    [TestMethod]
    public void Read_DamagedTableWithRightChecksums_IsCorrupt()
    {
        // An index without blocks, one that names more blocks than it holds, and one whose root has no such field.
        AssertCorrupt(Checked(Index([])[..4].Concat(new byte[28]).ToArray()));
        byte[] tooMany = Index([(0, 0)]);
        tooMany[20] = 200;
        AssertCorrupt(Checked(tooMany));
        byte[] noField = Index([(0, 0)]);
        noField[4] = 4;
        AssertCorrupt(Checked(noField));
        byte[] omitted = Index([(0, 0)]);
        omitted[8] = 0;
        AssertCorrupt(Checked(omitted));

        // A block whose entry has no whole value.
        byte[] block = Sealed([0, 0, 9, 0, .. Versioned("a", 1), 0, 0, 0x80, 0, 0, 0, 0, 0, 0, 0, 1]);
        AssertCorrupt([.. block, .. Checked(Index([(0, block.Length)]))]);
    }

    [TestMethod]
    public void Replay_LogCutShorterThanItsHeader_HasNoEntries() => Assert.IsEmpty(BadgerLog.Replay(new byte[3]).ToArray());

    [TestMethod]
    public void IsExpected_FailureOfADatabaseOrAFault_TellsThemApart()
    {
        Assert.IsTrue(BadgerCorruptException.IsExpected(new BadgerCorruptException()));
        Assert.IsTrue(BadgerCorruptException.IsExpected(new IOException()));
        Assert.IsTrue(BadgerCorruptException.IsExpected(new Scanner.DirectoryReadException("unreadable")));
        Assert.IsFalse(BadgerCorruptException.IsExpected(new InvalidOperationException()));
    }

    [TestMethod]
    public void Read_BlockOffsetAndLengthLeftOut_AreZero()
    {
        byte[] index = Index([(0, 0)]);
        index[34] = 0; // the field list's offset slot
        index[36] = 0; // and its length slot

        Assert.ThrowsExactly<BadgerCorruptException>(() => BadgerTable.Read(Checked(index), false, new BadgerBudget(100)).Count());
    }

    [TestMethod]
    public void Read_ChecksumOfAnotherAlgorithmOrAnUnknownField_IsJudgedByWhatItSays()
    {
        byte[] content = Index([]);
        List<byte> other = [];
        ProtoMessage.WriteNumber(other, 1, 1);
        ProtoMessage.WriteNumber(other, 2, ByteReading.Crc32C(content));
        ProtoMessage.WriteNumber(other, 3, 5);
        byte[] table = [.. content, 0, 0, 0, (byte)content.Length, .. other, 0, 0, 0, (byte)other.Count];

        AssertCorrupt(table);
    }

    private static IEnumerable<byte[]> Changed(byte[] file) => Enumerable.Range(0, file.Length).SelectMany(at => new byte[] { 0x00, 0x01, 0x80, 0xFF }.Select(value =>
    {
        byte[] changed = [.. file];
        changed[at] = value;
        return changed;
    }));

    private static void AssertCorrupt(byte[] table) =>
        Assert.ThrowsExactly<BadgerCorruptException>(() => BadgerTable.Read(table, false, new BadgerBudget(100)).Count());

    private static string? Text(BadgerDatabaseReader database, string key) =>
        database.Get(Encoding.UTF8.GetBytes(key)) is ReadOnlyMemory<byte> value ? Encoding.UTF8.GetString(value.Span) : null;

    private void Put(string name, byte[] content) => File.WriteAllBytes(Path.Join(_directory, name), content);

    private IReadOnlyList<ScanEntry> Listing() => new SystemScanFileSystem().ReadDirectory(_directory);

    private string[] Names() => [.. Listing().Select(file => file.Name)];

    private BadgerDatabaseReader Open() => BadgerDatabaseReader.Open(_directory, Listing());

    private string? Append(ulong version, params (string Key, byte[] Value)[] pairs) =>
        BadgerDatabaseWriter.Append(_directory, Listing(), version, pairs.Select(pair => (Encoding.UTF8.GetBytes(pair.Key), pair.Value)));
}
