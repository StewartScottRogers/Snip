using Snip.Csvkit.Agatesql.Compiling;
using Snip.Csvkit.Agatesql.Schema;

namespace Snip.Csvkit.Agatesql.Dialects.Sqlite;

/// <summary>Pins SQLAlchemy 2.1.10's <c>sqlite</c> dialect (<c>dialects/sqlite/base.py</c>) for agate-sql's tables.</summary>
[TestClass]
public sealed class SqliteDialectTests
{
    /// <summary>Registered as <c>sqlite</c>, with <c>SQLiteIdentifierPreparer.reserved_words</c> (lines 2015-2134).</summary>
    [TestMethod]
    public void Sqlite_Registered_UsesSqlitesReservedWords()
    {
        SqlDialect dialect = SqlDialectRegistry.Load("sqlite");

        Assert.AreSame(SqlDialectRegistry.Sqlite, dialect);
        Assert.AreEqual("sqlite", dialect.Name);
        Assert.HasCount(117, SqliteReservedWords.Words);
        Assert.AreSame(SqliteReservedWords.Words, dialect.Preparer.ReservedWords);
    }

    /// <summary>Words reserved on sqlite but not generically are quoted, and generic-only words are not.</summary>
    [TestMethod]
    [DataRow("key", "\"key\"")]
    [DataRow("index", "\"index\"")]
    [DataRow("values", "\"values\"")]
    [DataRow("user", "user")]
    [DataRow("array", "array")]
    [DataRow("table", "\"table\"")]
    public void Quote_Words_FollowSqlitesList(string name, string expected)
    {
        Assert.AreEqual(expected, SqlDialectRegistry.Sqlite.Preparer.Quote(name));
    }

    /// <summary>
    /// The full statement for every agate type, nullable and not, reserved and mixed-case names, a schema and a UNIQUE
    /// constraint: <c>SQLiteDDLCompiler.get_column_specification</c> (lines 1774-1827) adds only <c>NOT NULL</c>,
    /// <c>visit_unique_constraint</c> (lines 1858-1874) no <c>ON CONFLICT</c>, <c>post_create_table</c> (lines
    /// 1948-1960) nothing.
    /// </summary>
    [TestMethod]
    public void CompileCreateTable_EveryType_WritesSqliteText()
    {
        SqlColumn order = new("order", new SqlVarcharType(null), Nullable: false);
        SqlColumn amount = new("Amount", new SqlFloatType(), Nullable: true);
        SqlTable table = new(
            "sales",
            "main",
            [
                order,
                amount,
                new SqlColumn("paid", new SqlBooleanType(), Nullable: false),
                new SqlColumn("day", new SqlDateType(), Nullable: true),
                new SqlColumn("at", new SqlTimestampType(), Nullable: true),
                new SqlColumn("took", new SqlIntervalType(), Nullable: false),
            ],
            [order, amount]);

        string text = SqlDialectRegistry.Sqlite.CompileCreateTable(table);

        Assert.AreEqual(
            "\nCREATE TABLE main.sales (\n\t\"order\" VARCHAR NOT NULL, \n\t\"Amount\" FLOAT, \n\tpaid BOOLEAN NOT NULL, \n\tday DATE, \n\tat TIMESTAMP, \n\ttook DATETIME NOT NULL, \n\tUNIQUE (\"order\", \"Amount\")\n)\n\n",
            text);
    }

    /// <summary>The sqlite dialect's compilers are the generic ones.</summary>
    [TestMethod]
    public void Sqlite_Compilers_AreGeneric()
    {
        Assert.AreEqual(typeof(SqlTypeCompiler), SqlDialectRegistry.Sqlite.TypeCompiler.GetType());
        Assert.AreEqual(typeof(SqlDdlCompiler), SqlDialectRegistry.Sqlite.DdlCompiler.GetType());
    }
}
