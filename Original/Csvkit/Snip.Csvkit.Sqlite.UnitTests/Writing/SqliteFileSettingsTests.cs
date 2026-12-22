using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>The database header (fileformat2.html 1.3).</summary>
[TestClass]
public sealed class SqliteFileSettingsTests
{
    /// <summary>Every byte of a new database's header, by the offsets of 1.3's table.</summary>
    [TestMethod]
    public void ToNextHeader_NewFile_HoldsEveryField()
    {
        byte[] header = SqliteFileSettings.KeptFrom([]).ToNextHeader(pageCount: 5);

        string expected = string.Concat(
            "53514C69746520666F726D6174203300", // 0: "SQLite format 3\0"
            "1000", // 16: page size 4096
            "0101", // 18: rollback-journal write and read versions
            "00", // 20: reserved bytes
            "402020", // 21: payload fractions 64, 32, 32
            "00000001", // 24: change counter
            "00000005", // 28: pages
            "0000000000000000", // 32: no freelist
            "00000001", // 40: schema cookie
            "00000004", // 44: schema format 4
            "00000000", // 48: default cache size
            "00000000", // 52: no auto-vacuum
            "00000001", // 56: text encoding 1, UTF-8
            "00000000", // 60: user version
            "00000000", // 64: no incremental vacuum
            "00000000", // 68: application id
            new string('0', 40), // 72: reserved for expansion
            "00000001", // 92: version-valid-for, the change counter
            "002E8A14"); // 96: SQLite 3.50.4
        Assert.AreEqual(expected, Convert.ToHexString(header));
    }

    [TestMethod]
    [DataRow(512, "0200")]
    [DataRow(32768, "8000")]
    [DataRow(65536, "0001", DisplayName = "1.3.2: 65536 is written as 1")]
    public void KeptFrom_HeaderItWrote_KeepsEverySettingAndCountsOneChange(int pageSize, string pageSizeBytes)
    {
        SqliteFileSettings settings = new()
        {
            PageSize = pageSize,
            ReservedBytes = 12,
            ChangeCounter = 41,
            SchemaCookie = 7,
            CacheSize = 0xFFFFFFFE,
            TextEncodingNumber = 3,
            UserVersion = 0x01020304,
            ApplicationId = 0x80000001,
        };

        byte[] header = settings.ToNextHeader(9);

        Assert.AreEqual(pageSizeBytes, Convert.ToHexString(header.AsSpan(16, 2)));
        Assert.AreEqual(settings with { ChangeCounter = 42, SchemaCookie = 8 }, SqliteFileSettings.KeptFrom(header));
    }

    /// <summary>1.3.13; a file with no tables yet holds encoding 0 (observed), and a file with tables may not.</summary>
    [TestMethod]
    public void KeptFrom_NoTextEncodingYet_ChoosesUtf8()
    {
        byte[] header = new SqliteFileSettings { TextEncodingNumber = 0 }.ToNextHeader(1);

        Assert.AreEqual(1u, SqliteFileSettings.KeptFrom(header).TextEncodingNumber);
    }

    [TestMethod]
    public void ToNextHeader_LargestCounters_StartAgain()
    {
        byte[] header = new SqliteFileSettings { ChangeCounter = uint.MaxValue, SchemaCookie = uint.MaxValue }.ToNextHeader(1);

        Assert.AreEqual("00000000", Convert.ToHexString(header.AsSpan(24, 4)));
        Assert.AreEqual("00000000", Convert.ToHexString(header.AsSpan(40, 4)));
    }
}
