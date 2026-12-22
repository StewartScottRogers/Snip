using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>SQLAlchemy 2.1.10 <c>dialects/sqlite/pysqlite.py</c>, <c>create_connect_args</c> (from line 789).</summary>
[TestClass]
public sealed class SqliteUrlTests
{
    [TestMethod]
    [DataRow("sqlite://", null)]
    [DataRow("sqlite:///", null)]
    [DataRow("sqlite:///:memory:", null)]
    [DataRow("sqlite://:0/x.db", "x.db")]
    [DataRow("sqlite:///x.db?timeout=1_0.5&timeout=.5e3&timeout=-inf&check_same_thread=False&cached_statements=+9&detect_types=0&uri=no&isolation_level=immediate&other=1", "x.db")]
    public void FindPath_Url_IsTheFileOrNone(string url, string? expected)
    {
        Assert.AreEqual(expected, SqliteUrl.FindPath(DatabaseUrl.Parse(url)));
    }

    /// <summary>pysqlite.py lines 790-797. Only the password's place shows.</summary>
    [TestMethod]
    [DataRow("sqlite://x.db", "sqlite://x.db")]
    [DataRow("sqlite://bob:secret@/x.db", "sqlite://bob:***@/x.db")]
    [DataRow("sqlite://:secret@/x.db", "sqlite://:***@/x.db")]
    [DataRow("sqlite://:1/x.db", "sqlite://:1/x.db")]
    public void FindPath_UrlWithAServer_IsSqlalchemysErrorWithoutThePassword(string url, string shown)
    {
        AssertRefused(
            url,
            "ArgumentError",
            $"Invalid SQLite URL: {shown}\nValid SQLite URL forms are:\n sqlite:///:memory: (or, sqlite://)\n sqlite:///relative/path/to/file.db\n sqlite:////absolute/path/to/file.db");
    }

    /// <summary>util/langhelpers.py <c>coerce_kw_type</c>, CPython v3.14.0 Modules/_sqlite/connection.c and Objects/unicodeobject.c.</summary>
    [TestMethod]
    [DataRow("sqlite:///x.db?uri=Maybe", "ValueError", "String is not true/false: 'maybe'")]
    [DataRow("sqlite:///x.db?timeout=soon", "ValueError", "could not convert string to float: 'soon'")]
    [DataRow("sqlite:///x.db?cached_statements=1.5", "ValueError", "invalid literal for int() with base 10: '1.5'")]
    [DataRow("sqlite:///x.db?isolation_level=high", "ValueError", "isolation_level string must be '', 'DEFERRED', 'IMMEDIATE', or 'EXCLUSIVE'")]
    [DataRow("sqlite:///x%00.db", "ValueError", "embedded null byte")]
    [DataRow("sqlite:///file:x.db?mode=ro&uri=true", "NotImplementedError", "Snip does not support uri=true in a sqlite URL")]
    [DataRow("sqlite:///x.db?detect_types=1", "NotImplementedError", "Snip does not support detect_types in a sqlite URL")]
    public void FindPath_ValueThatCannotBeUsed_IsRefused(string url, string type, string message)
    {
        AssertRefused(url, type, message);
    }

    /// <summary>pysqlite.py <c>_is_url_file_db</c>.</summary>
    [TestMethod]
    [DataRow("sqlite://", false)]
    [DataRow("sqlite:///x.db", true)]
    [DataRow("sqlite:///x.db?mode=ro", true)]
    [DataRow("sqlite:///x.db?mode=memory", false)]
    public void UsesQueuePool_Url_IsForAFile(string url, bool expected)
    {
        Assert.AreEqual(expected, SqliteUrl.UsesQueuePool(DatabaseUrl.Parse(url)));
    }

    private static void AssertRefused(string url, string type, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => SqliteUrl.FindPath(DatabaseUrl.Parse(url)));

        Assert.AreEqual(type, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
