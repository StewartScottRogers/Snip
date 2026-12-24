using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>Values too big to make: SQLite's <c>string or blob too big</c>, observed from the sqlite3 3.50.4 shell.</summary>
[TestClass]
public sealed class SqlValueSizeTests
{
    [TestMethod]
    public void Join_TwoTexts_IsBoth()
    {
        SqlValue joined = SqlValueSize.Join("a", "é");

        Assert.AreEqual("aé", joined.Text);
    }

    /// <summary>The limit counts UTF-8 bytes: 400 million euro signs are 1.2 billion.</summary>
    [TestMethod]
    public void Join_MoreThanABillionBytes_IsSqliteError()
    {
        string half = new('€', 200_000_000);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqlValueSize.Join(half, half));

        Assert.AreEqual("string or blob too big", error.Message);
    }

    [TestMethod]
    public void Make_MoreThanMemoryAllows_IsSqliteError()
    {
        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqlValueSize.Make(() => throw new OutOfMemoryException()));

        Assert.AreEqual("string or blob too big", error.Message);
        Assert.AreEqual(PythonSqliteErrorClass.DataError, error.PythonClass);
    }
}
