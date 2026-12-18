using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// BEGIN, COMMIT, END, ROLLBACK, SAVEPOINT and RELEASE (sqlite.org <c>lang_transaction.html</c>,
/// <c>lang_savepoint.html</c>, SQLite 3.50.4). Rows the pages do not settle are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTransactionParserTests
{
    [TestMethod]
    [DataRow("BEGIN", SqlTransactionKind.Deferred)]
    [DataRow("BEGIN TRANSACTION", SqlTransactionKind.Deferred)]
    [DataRow("begin deferred transaction foo", SqlTransactionKind.Deferred)]
    [DataRow("BEGIN IMMEDIATE", SqlTransactionKind.Immediate)]
    [DataRow("BEGIN EXCLUSIVE TRANSACTION 'x'", SqlTransactionKind.Exclusive)]
    public void ParseBegin_Kind_IsKept(string sql, SqlTransactionKind kind)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlBeginStatement(kind), statement);
    }

    [TestMethod]
    [DataRow("COMMIT")]
    [DataRow("COMMIT TRANSACTION")]
    [DataRow("END")]
    [DataRow("end transaction foo")]
    public void ParseCommit_EitherSpelling_IsACommit(string sql)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlCommitStatement(), statement);
    }

    [TestMethod]
    [DataRow("ROLLBACK", null)]
    [DataRow("ROLLBACK TRANSACTION", null)]
    [DataRow("ROLLBACK TO s", "s")]
    [DataRow("rollback transaction to savepoint s", "s")]
    [DataRow("ROLLBACK TRANSACTION x TO 's'", "s")]
    public void ParseRollback_Savepoint_IsKept(string sql, string? savepoint)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlRollbackStatement(savepoint), statement);
    }

    [TestMethod]
    public void ParseSavepointAndRelease_Names_AreKept()
    {
        SqlList<SqlStatement> statements = Sql.Parsing.Statements.SqlStatementParser.Parse("SAVEPOINT 's'; RELEASE s; RELEASE SAVEPOINT \"s\"", new StatementClauseParser());

        Assert.AreEqual(new SqlList<SqlStatement>([new SqlSavepointStatement("s"), new SqlReleaseStatement("s"), new SqlReleaseStatement("s")]), statements);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("begin 'x'", "near \"'x'\": syntax error")]
    [DataRow("begin foo", "near \"foo\": syntax error")]
    [DataRow("begin \"IMMEDIATE\"", "near \"\"IMMEDIATE\"\": syntax error")]
    [DataRow("begin transaction a b", "near \"b\": syntax error")]
    [DataRow("commit foo", "near \"foo\": syntax error")]
    [DataRow("rollback to;", "near \";\": syntax error")]
    [DataRow("rollback to savepoint;", "near \";\": syntax error")]
    [DataRow("savepoint;", "near \";\": syntax error")]
    [DataRow("release;", "near \";\": syntax error")]
    [DataRow("release savepoint;", "near \";\": syntax error")]
    [DataRow("savepoint s x", "near \"x\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
