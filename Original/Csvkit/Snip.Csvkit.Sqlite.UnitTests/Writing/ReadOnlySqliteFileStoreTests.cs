using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Snip's own (ADR-0183): SQLite's text for SQLITE_READONLY (rescode.html, 8) starts each refusal.</summary>
[TestClass]
public sealed class ReadOnlySqliteFileStoreTests
{
    [TestMethod]
    public void EveryChange_IsRefused()
    {
        ReadOnlySqliteFileStore store = new(new MemorySqliteFileStore());
        Action[] changes =
        [
            () => store.OpenToReplace("x.db"),
            () => store.CreateNew("x.db"),
            () => store.CopyAccess("x.db", "y.db"),
            () => store.FlushToDisk(Stream.Null),
            () => store.Move("x.db", "y.db", replaceExisting: true),
            () => store.Delete("x.db"),
        ];

        foreach (Action change in changes)
        {
            StringAssert.StartsWith(Assert.ThrowsExactly<Sql.SqlException>(change).Message, "attempt to write a readonly database: ");
        }
    }

    [TestMethod]
    public void Open_ExistingFile_IsReadAndASaveIsRefused()
    {
        MemorySqliteFileStore files = new();
        DatabaseConnection writer = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, files);
        writer.Execute("create table t(a)");
        writer.Close();
        byte[] before = [.. files.Files["/db/x.db"]];
        DatabaseConnection reader = DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, new ReadOnlySqliteFileStore(files));

        Assert.IsEmpty(reader.Execute("select * from t").Rows);
        reader.Close();
        reader.Execute("drop table t");

        StringAssert.Contains(Assert.ThrowsExactly<Sql.SqlException>(reader.Close).Message, "attempt to write a readonly database: ");
        CollectionAssert.AreEqual(before, files.Files["/db/x.db"].ToArray());
        Assert.HasCount(1, files.Files);
    }

    [TestMethod]
    public void Open_MissingFile_IsRefusedAndNotCreated()
    {
        MemorySqliteFileStore files = new();

        Assert.ThrowsExactly<Sql.SqlException>(() => DatabaseConnection.Open("sqlite:///x.db", [], TimeProvider.System, new ReadOnlySqliteFileStore(files)));

        Assert.IsEmpty(files.Files);
    }
}
