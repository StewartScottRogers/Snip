using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Hot journals and write-ahead logs beside a database (fileformat2.html 1.1, 3, 4).</summary>
[TestClass]
public sealed class SqliteUnfinishedTransactionTests
{
    private static readonly byte[] JournalMagic = [0xD9, 0xD5, 0x05, 0xF9, 0x20, 0xA1, 0x63, 0xD7];

    [TestMethod]
    public void RequireNone_JournalWithAHeader_IsRefused()
    {
        MemorySqliteFileStore files = new() { Files = { ["/d-journal"] = [.. JournalMagic, .. new byte[504]] } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqliteUnfinishedTransaction.RequireNone(files, "/d", "/d"));

        Assert.AreEqual("a rollback journal beside it, /d-journal, holds a transaction that is not finished; close the programs using the database, or open it with sqlite3 to recover it", error.Message);
    }

    [TestMethod]
    public void RequireNone_WriteAheadLogWithContent_IsRefused()
    {
        MemorySqliteFileStore files = new() { Files = { ["/d-wal"] = [0] } };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqliteUnfinishedTransaction.RequireNone(files, "/d", "/d"));

        Assert.StartsWith("a write-ahead log beside it, /d-wal, holds", error.Message);
    }

    /// <summary>journal_mode TRUNCATE leaves an empty journal and PERSIST one whose header is zero.</summary>
    [TestMethod]
    public void RequireNone_FinishedTransactionsFiles_AreAllowed()
    {
        byte[] persisted = [.. new byte[28], .. Enumerable.Repeat((byte)7, 600)];

        SqliteUnfinishedTransaction.RequireNone(new MemorySqliteFileStore(), "/d", "/d");
        SqliteUnfinishedTransaction.RequireNone(new MemorySqliteFileStore { Files = { ["/d-journal"] = [], ["/d-wal"] = [] } }, "/d", "/d");
        SqliteUnfinishedTransaction.RequireNone(new MemorySqliteFileStore { Files = { ["/d-journal"] = persisted } }, "/d", "/d");
    }
}
