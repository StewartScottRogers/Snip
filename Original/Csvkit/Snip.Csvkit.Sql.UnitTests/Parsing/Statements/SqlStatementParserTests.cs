using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;
using Snip.Csvkit.Sql.Parsing.Statements;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// Statements in sequence and the choice of statement by its first keyword (sqlite.org <c>lang.html</c>, SQLite
/// 3.50.4). Error rows are observed from the pinned sqlite3 3.50.4 shell; statements outside the subset are the
/// syntax error at their first keyword this library does not take.
/// </summary>
[TestClass]
public sealed class SqlStatementParserTests
{
    [TestMethod]
    public void Parse_StatementsBetweenSemicolons_AreEachParsedAndEmptyOnesSkipped()
    {
        SqlList<SqlStatement> statements = SqlStatementParser.Parse(";; BEGIN;; COMMIT ; ", new StatementClauseParser());

        Assert.AreEqual(new SqlList<SqlStatement>([new SqlBeginStatement(SqlTransactionKind.Deferred), new SqlCommitStatement()]), statements);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" -- only a comment")]
    [DataRow(";")]
    public void Parse_NoStatement_IsEmpty(string sql)
    {
        SqlList<SqlStatement> statements = SqlStatementParser.Parse(sql, new StatementClauseParser());

        Assert.IsEmpty(statements);
    }

    [TestMethod]
    [DataRow("SELECT 1")]
    [DataRow("VALUES 1")]
    public void ParseStatement_Select_IsGivenToTheSelectParser(string sql)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(ExpressionTrees.Select(Integer("1"), "1"), statement);
    }

    [TestMethod]
    [DataRow("WITH x AS (SELECT 1) SELECT 2")]
    [DataRow("WITH x AS (SELECT 1) VALUES 2")]
    public void ParseStatement_WithThenSelect_PutsTheClauseOnTheSelect(string sql)
    {
        SqlStatement statement = ParseOne(sql);

        SqlCommonTableExpression cte = new("x", [], SqlMaterialization.Default, ExpressionTrees.Select(Integer("1"), "1"));
        Assert.AreEqual(ExpressionTrees.Select(Integer("2"), "2") with { With = [cte] }, statement);
    }

    [TestMethod]
    [DataRow("WITH x AS (SELECT 1) INSERT INTO t VALUES (1)", typeof(SqlInsertStatement))]
    [DataRow("WITH x AS (SELECT 1) REPLACE INTO t VALUES (1)", typeof(SqlInsertStatement))]
    [DataRow("WITH x AS (SELECT 1) UPDATE t SET a = 1", typeof(SqlUpdateStatement))]
    [DataRow("WITH x AS (SELECT 1) DELETE FROM t", typeof(SqlDeleteStatement))]
    public void ParseStatement_WithThenChange_GivesTheChangeTheClause(string sql, Type expected)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.IsInstanceOfType(statement, expected);
        SqlCommonTableExpression cte = new("x", [], SqlMaterialization.Default, ExpressionTrees.Select(Integer("1"), "1"));
        SqlList<SqlCommonTableExpression> with = statement switch
        {
            SqlInsertStatement insert => insert.With,
            SqlUpdateStatement update => update.With,
            _ => ((SqlDeleteStatement)statement).With,
        };
        Assert.AreEqual(new SqlList<SqlCommonTableExpression>([cte]), with);
    }

    [TestMethod]
    [DataRow("WITH x AS (SELECT 1) CREATE TABLE z(a)", "near \"CREATE\": syntax error")]
    [DataRow("WITH x AS (SELECT 1) begin", "near \"begin\": syntax error")]
    [DataRow("WITH x AS (SELECT 1) ", "incomplete input")]
    [DataRow("WITH x AS (SELECT 1) foo", "near \"foo\": syntax error")]
    [DataRow("foo", "near \"foo\": syntax error")]
    [DataRow("1", "near \"1\": syntax error")]
    [DataRow("pragma foo", "near \"pragma\": syntax error")]
    [DataRow("EXPLAIN SELECT 1", "near \"EXPLAIN\": syntax error")]
    [DataRow("ALTER TABLE t ADD COLUMN d", "near \"ALTER\": syntax error")]
    [DataRow("DROP TABLE t u", "near \"u\": syntax error")]
    [DataRow("COMMIT foo", "near \"foo\": syntax error")]
    [DataRow("BEGIN; COMMIT x", "near \"x\": syntax error")]
    public void Parse_NotAStatementOrNotEnded_IsASyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    public void ParseStatement_ReadsOneStatement_LeavesTheCursorOnItsSemicolon()
    {
        SqlStatementParser parser = new(new SqlTokenCursor("COMMIT; foo"), new StatementClauseParser());

        SqlStatement statement = parser.ParseStatement();

        Assert.AreEqual(new SqlCommitStatement(), statement);
        Assert.IsTrue(parser.Cursor.IsSymbol(";"));
    }

    [TestMethod]
    public void Constructor_SharesTheCursorWithTheExpressionParser()
    {
        SqlTokenCursor cursor = new("a");
        StatementClauseParser clauses = new();

        SqlStatementParser parser = new(cursor, clauses);

        Assert.AreSame(cursor, parser.Expressions.Cursor);
        Assert.AreSame(clauses, parser.Clauses);
        Assert.AreSame(clauses, parser.Expressions.SelectParser);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlStatementParser(null!, new StatementClauseParser()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlStatementParser(new SqlTokenCursor(""), null!));
    }
}
