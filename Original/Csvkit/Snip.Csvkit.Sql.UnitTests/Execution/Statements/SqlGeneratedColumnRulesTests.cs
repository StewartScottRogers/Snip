using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// What <c>CREATE TABLE</c> allows of a generated column: sqlite.org <c>gencol.html</c> 2.3, SQLite 3.50.4 documentation.
/// Messages and which of two faults is named were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlGeneratedColumnRulesTests
{
    [TestMethod]
    [DataRow("a AS (1)", "must have at least one non-generated column")]
    [DataRow("a AS (1), b AS (2) STORED", "must have at least one non-generated column")]
    [DataRow("a, b AS (a) PRIMARY KEY", "generated columns cannot be part of the PRIMARY KEY")]
    [DataRow("a, b PRIMARY KEY AS (a)", "generated columns cannot be part of the PRIMARY KEY")]
    [DataRow("a, b AS (a), PRIMARY KEY(b)", "generated columns cannot be part of the PRIMARY KEY")]
    [DataRow("a, b AS (a), PRIMARY KEY(a, b COLLATE NOCASE)", "generated columns cannot be part of the PRIMARY KEY")]
    [DataRow("a PRIMARY KEY, b AS (a) PRIMARY KEY", "table \"t\" has more than one primary key")]
    [DataRow("a, b AS (a), PRIMARY KEY(a+b)", "expressions prohibited in PRIMARY KEY and UNIQUE constraints")]
    [DataRow("a, b AS (a) DEFAULT 5", "cannot use DEFAULT on a generated column")]
    [DataRow("a, b AS (a) DEFAULT NULL", "cannot use DEFAULT on a generated column")]
    [DataRow("a, b DEFAULT 5 AS (a)", "error in generated column \"b\"")]
    [DataRow("a, b DEFAULT NULL AS (a)", "error in generated column \"b\"")]
    [DataRow("a, b AS (a) AS (a)", "error in generated column \"b\"")]
    [DataRow("a, b COLLATE nope AS (a)", "no such collation sequence: nope")]
    [DataRow("a ANY, b FOO AS (a)) STRICT; SELECT (1", "unknown datatype for t.b: \"FOO\"", DisplayName = "A STRICT table's generated column has a type")]
    [DataRow("a ANY, b AS (a)) STRICT; SELECT (1", "missing datatype for t.b")]
    public void Create_ColumnThatMayNotBeGenerated_IsSqliteError(string columns, string expected)
    {
        string error = ErrorOf($"CREATE TABLE t({columns})");

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("zz", "no such column: zz")]
    [DataRow("rowid", "no such column: rowid")]
    [DataRow("new.a", "no such column: new.a")]
    [DataRow("t.a", "the \".\" operator prohibited in generated columns")]
    [DataRow("1 + abs(main.t.a)", "the \".\" operator prohibited in generated columns")]
    [DataRow("(SELECT 1)", "subqueries prohibited in generated columns")]
    [DataRow("EXISTS(SELECT 1)", "subqueries prohibited in generated columns")]
    [DataRow("a IN (SELECT 1)", "subqueries prohibited in generated columns")]
    [DataRow("a IN t", "subqueries prohibited in generated columns")]
    [DataRow("?1", "parameters prohibited in generated columns")]
    [DataRow("random()", "non-deterministic functions prohibited in generated columns")]
    [DataRow("a || RandomBlob(2)", "non-deterministic functions prohibited in generated columns")]
    [DataRow("CURRENT_TIMESTAMP", "non-deterministic functions prohibited in generated columns")]
    [DataRow("CURRENT_DATE", "non-deterministic functions prohibited in generated columns")]
    [DataRow("a > CURRENT_TIME", "non-deterministic functions prohibited in generated columns")]
    [DataRow("nofunc(a)", "no such function: nofunc")]
    [DataRow("abs()", "wrong number of arguments to function abs()")]
    [DataRow("count(a)", "misuse of aggregate function count()")]
    [DataRow("(a, 1)", "row value misused")]
    public void Create_ExpressionThatIsNotAllowed_IsSqliteError(string expression, string expected)
    {
        string error = ErrorOf($"CREATE TABLE t(a, b AS ({expression}))");

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("a, b AS (b)", "b")]
    [DataRow("a, b AS (c), c AS (b)", "c")]
    [DataRow("a, b AS (c), c AS (b), d AS (b)", "b", DisplayName = "Followed from the last column back")]
    [DataRow("a, d AS (b), b AS (c), c AS (b)", "c")]
    [DataRow("a, d AS (d), e AS (d)", "d")]
    public void Create_VirtualColumnsInACircle_NamesTheFirstMetTwice(string columns, string expected)
    {
        string error = ErrorOf($"CREATE TABLE t({columns})");

        Assert.AreEqual($"generated column loop on \"{expected}\"", error);
    }

    [TestMethod]
    [DataRow("a, b GENERATED ALWAYS AS (a) VIRTUAL")]
    [DataRow("a, b AS (a) STORED UNIQUE NOT NULL CHECK(b > 0) REFERENCES u(x)")]
    [DataRow("a, b INT CONSTRAINT made AS (a) COLLATE NOCASE")]
    [DataRow("b AS (a), a")]
    [DataRow("a, b AS (a COLLATE nope)", DisplayName = "Observed: an unknown collation in the expression is not looked up yet")]
    [DataRow("a, b AS (date('now'))", DisplayName = "Observed: refused only when a row needs it")]
    [DataRow("a, rowid, b AS (rowid)", DisplayName = "A real column of that name")]
    public void Create_ColumnThatMayBeGenerated_IsMade(string columns)
    {
        string transcript = Run($"CREATE TABLE t({columns}); SELECT 'made'");

        Assert.AreEqual("'made'", transcript);
    }

    [TestMethod]
    public void ColumnsOf_TableWithoutGeneratedColumns_IsNull()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a); CREATE TABLE u(a, b AS (a))");

        SqlTable plain = database.Catalogue.FindTable(new(null, "t"))!;
        SqlTable generated = database.Catalogue.FindTable(new(null, "u"))!;

        Assert.IsNull(plain.Generated);
        Assert.IsNotNull(generated.Generated);
    }
}
