using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// The executor: statements are atomic (<c>lang_conflict.html</c>), commit as they end outside a transaction
/// (<c>lang_transaction.html</c>), and read the environment's parameters and time. Rows observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlStatementExecutorTests
{
    [TestMethod]
    public void Execute_Select_IsRefusedForTheSelectExecutor()
    {
        SqlStatementExecutor database = NewDatabase();

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => database.Execute(Parse("SELECT 1")[0]));

        StringAssert.StartsWith(error.Message, "SqlSelectStatement is not a statement this executor runs");
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        SqlSelectEnvironment environment = new(new SqlCatalogue(), SqlFunctionRegistry.BuiltIn, StatementTime);

        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlStatementExecutor(null!, environment));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlStatementExecutor(new SqlCatalogue(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => NewDatabase().Execute(null!));
    }

    /// <summary>An error part way through a statement undoes the rows it already wrote (observed: ABORT).</summary>
    [TestMethod]
    public void Execute_ErrorMidStatement_UndoesTheStatement()
    {
        string transcript = Run("CREATE TABLE t(a); INSERT INTO t VALUES(1), (abs(-9223372036854775808)); SELECT * FROM t");

        Assert.AreEqual("error: integer overflow", transcript);
    }

    [TestMethod]
    public void Execute_Transaction_IsReportedByTheCatalogue()
    {
        SqlStatementExecutor database = NewDatabase();

        Run(database, "BEGIN");
        bool during = database.Catalogue.IsInTransaction;
        Run(database, "COMMIT");

        Assert.IsTrue(during);
        Assert.IsFalse(database.Catalogue.IsInTransaction);
    }

    [TestMethod]
    public void Execute_Parameters_AreBound()
    {
        SqlSelectEnvironment environment = new(new SqlCatalogue(), SqlFunctionRegistry.BuiltIn, StatementTime)
        {
            Parameters = new Dictionary<string, SqlValue> { [":p"] = SqlValue.FromInteger(2) },
        };
        SqlStatementExecutor database = new(new SqlCatalogue(), environment);

        string transcript = Run(database, "CREATE TABLE t(a, b); INSERT INTO t VALUES(:p, ?9); UPDATE t SET b = :p + 1 WHERE a = :p; SELECT * FROM t; UPDATE t SET a = ?9; SELECT * FROM t");

        Assert.AreEqual("2,3\nNULL,3", transcript);
    }

    [TestMethod]
    public void Execute_StatementTime_IsReadBySet()
    {
        string transcript = Run("CREATE TABLE t(a); INSERT INTO t VALUES(1); UPDATE t SET a = CURRENT_TIMESTAMP; SELECT * FROM t");

        Assert.AreEqual("'2026-12-18 07:09:05'", transcript);
    }

    [TestMethod]
    [DataRow("UPDATE t SET a = 9 WHERE a IN e", "1,1", DisplayName = "lang_expr 8: IN a table")]
    [DataRow("UPDATE t SET a = 9 WHERE EXISTS (SELECT 1 FROM e WHERE e.a = t.a)", "1,1")]
    [DataRow("UPDATE t SET a = (SELECT t.a + 1)", "1,2", DisplayName = "A subquery reads the outer row")]
    public void Execute_Subquery_ReadsTheCatalogue(string sql, string expected)
    {
        string rows = RunAndDump("CREATE TABLE t(a); INSERT INTO t VALUES(1); CREATE TABLE e(a);" + sql, "t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    public void Execute_InTableFunction_IsNoSuchTable()
    {
        string error = ErrorOf("CREATE TABLE t(a); INSERT INTO t VALUES(1); DELETE FROM t WHERE a IN foo(1)");

        Assert.AreEqual("no such table: foo", error);
    }

    [TestMethod]
    public void ResolveAggregate_Outside_IsMisuse()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a)");
        SqlTableRowScope scope = new(new SqlStatementContext(database.Catalogue, database.Select, new SqlStatementOutcome()), database.Catalogue.FindTable(new Sql.Ast.SqlQualifiedName(null, "t"))!, null, 1, null);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => scope.ResolveAggregate(new Sql.Ast.Expressions.SqlFunctionCallExpression("max", false, false, [], [], null)));

        Assert.AreEqual("misuse of aggregate function max()", error.Message);
        Assert.ThrowsExactly<ArgumentNullException>(() => scope.ResolveAggregate(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => scope.TryResolveColumn(null!, out _));
        Assert.ThrowsExactly<ArgumentNullException>(() => scope.BindParameter(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => scope.ReadTable(null!));
    }

    [TestMethod]
    public void TryFindTable_UnknownName_IsFalse()
    {
        SqlCatalogue catalogue = new();

        bool found = catalogue.TryFindTable(new Sql.Ast.SqlQualifiedName("nope", "t"), out SqlTableContents? table);

        Assert.IsFalse(found);
        Assert.IsNull(table);
        Assert.ThrowsExactly<ArgumentNullException>(() => catalogue.TryFindTable(null!, out _));
    }

    [TestMethod]
    [DataRow("a", "A", true)]
    [DataRow("é", "É", false)]
    [DataRow(null, null, true)]
    [DataRow("a", null, false)]
    [DataRow(null, "a", false)]
    public void NameComparer_Equals_IgnoresAsciiCaseOnly(string? left, string? right, bool expected)
    {
        bool equal = SqlNameComparer.Instance.Equals(left, right);

        Assert.AreEqual(expected, equal);
    }

    /// <summary>lang_conflict: FAIL keeps the rows written before it, in a statement with a WITH clause too (observed).</summary>
    [TestMethod]
    [DataRow("WITH q AS (SELECT 1) INSERT OR FAIL INTO t VALUES(7,1),(1,2)", "1,1\n7,1")]
    [DataRow("WITH q AS (SELECT 1) UPDATE OR FAIL t SET b=9, a=CASE a WHEN 1 THEN 5 ELSE 5 END", "5,9\n2,2")]
    public void Execute_WithAndFail_KeepsEarlierRows(string sql, string expected)
    {
        string setup = "CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,1);" + (sql.Contains("UPDATE", StringComparison.Ordinal) ? "INSERT INTO t VALUES(2,2);" : string.Empty);

        string transcript = Run(NewDatabaseWithEveryStage(), setup + sql + "; SELECT * FROM t");

        Assert.AreEqual("error: UNIQUE constraint failed: t.a\n" + expected, transcript);
    }
}
