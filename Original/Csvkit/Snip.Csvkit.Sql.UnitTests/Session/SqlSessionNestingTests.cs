using System.Runtime.ExceptionServices;
using System.Text;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>
/// Deeply nested SQL is answered or refused, never a stack overflow, which would end the test process. Every statement
/// runs from a thread with a 1 MB stack, the size of a Windows main thread's (ADR-0177).
/// </summary>
[TestClass]
public sealed class SqlSessionNestingTests
{
    private const string TooLarge = "Expression tree is too large (maximum depth 1000)";

    private const string TooManyLevels = "parser stack overflow";

    /// <summary>The longest nesting of each kind the sqlite3 3.50.4 shell takes, and one more (observed).</summary>
    [TestMethod]
    [DataRow("", "NOT ", "1", "", "", 999, "0")]
    [DataRow("", "- ", "1", "", "", 999, "-1")]
    [DataRow("", "~ ", "1", "", "", 999, "-2")]
    [DataRow("1", "", "", "+1", "", 999, "1000")]
    [DataRow("1", "", "", " AND 1", "", 999, "1")]
    [DataRow("1", "", "", " ISNULL", "", 999, "0")]
    [DataRow("1", "", "", " NOT NULL", "", 999, "1")]
    [DataRow("1", "", "", " IS 1", "", 999, "1")]
    [DataRow("1", "", "", " = 1", "", 999, "1")]
    [DataRow("1", "", "", " LIKE 1", "", 999, "1")]
    [DataRow("1", "", "", " NOT LIKE 1", "", 499, "0")]
    [DataRow("1", "", "", " BETWEEN 0 AND 1", "", 999, "1")]
    [DataRow("1", "", "", " NOT BETWEEN 0 AND 1", "", 499, "0")]
    [DataRow("1", "", "", " IN (1, 2)", "", 999, "1")]
    [DataRow("1", "", "", " NOT IN (1, 2)", "", 499, "0")]
    [DataRow("1", "", "", " IN (1)", "", 998, "1")]
    [DataRow("", "1 IN (", "1", ")", "", 499, "1")]
    [DataRow("", "1 IN (2, ", "1", ")", "", 999, "1")]
    [DataRow("", "abs(", "1", ")", "", 999, "1")]
    [DataRow("", "abs(", "random() IS NULL", ")", "", 998, "0")]
    [DataRow("", "coalesce(1, ", "1", ")", "", 999, "1")]
    [DataRow("", "CASE WHEN 1 THEN ", "1", " END", "", 999, "1")]
    [DataRow("", "CAST(", "1", " AS INT)", "", 999, "1")]
    [DataRow("", "(SELECT ", "1", ")", "", 43, "1")]
    [DataRow("", "EXISTS (SELECT ", "1", ")", "", 43, "1")]
    [DataRow("", "1 IN (SELECT ", "1", ")", "", 43, "1")]
    [DataRow("(SELECT 1", "", "", "+1", ")", 498, "499")]
    [DataRow("(SELECT 1)", "", "", "+1", "", 997, "998")]
    [DataRow("(SELECT 1 WHERE 1", "", "", "+1", ")", 498, "1")]
    [DataRow("(SELECT 1 ORDER BY 1", "", "", "+1", ")", 498, "1")]
    [DataRow("(SELECT 1 GROUP BY 1", "", "", "+1", ")", 498, "1")]
    [DataRow("(SELECT 1 GROUP BY 1 HAVING 1", "", "", "+1", ")", 498, "1")]
    [DataRow("(SELECT 1 LIMIT 1", "", "", "+1", ")", 497, "1")]
    [DataRow("(VALUES (1", "", "", "+1", "))", 498, "499")]
    [DataRow("(SELECT 1", "", "", "+1", " UNION SELECT 1)", 498, "1")]
    [DataRow("(SELECT 1 UNION SELECT 1", "", "", "+1", ")", 498, "1")]
    [DataRow("(SELECT x FROM (SELECT 1", "", "", "+1", " AS x))", 997, "998")]
    [DataRow("(WITH t AS (SELECT 1", "", "", "+1", " AS x) SELECT x FROM t)", 997, "998")]
    [DataRow("(SELECT 1 FROM (SELECT 1) a JOIN (SELECT 1) b ON 1", "", "", "+1", ")", 997, "1")]
    [DataRow("1", "", "", "+1", " IN (SELECT 1)", 997, "0")]
    [DataRow("1 IN ((SELECT 1)", "", "", "+1", ")", 996, "0")]
    public void Execute_NestedToSqlitesLimit_AnswersAndRefusesOneMore(string start, string open, string middle, string close, string end, int deepest, string expected)
    {
        string atTheLimit = AnswerOnSmallStack("SELECT " + start + Nested(open, middle, close, deepest) + end);
        string pastIt = AnswerOnSmallStack("SELECT " + start + Nested(open, middle, close, deepest + 1) + end);

        Assert.AreEqual((expected, TooLarge), (atTheLimit, pastIt));
    }

    /// <summary>What SQLite's limit does not count: the shell answers each of these, and so does this library.</summary>
    [TestMethod]
    [DataRow("(", "1", ")", 2400, "1")]
    [DataRow("+", "1", "", 2400, "1")]
    [DataRow("", "1", " COLLATE NOCASE", 2400, "1")]
    [DataRow("1 BETWEEN 0 AND (", "1", ")", 500, "1")]
    [DataRow("(SELECT * FROM (SELECT ", "1", "))", 43, "1")]
    public void Execute_NestingSqliteDoesNotCount_Answers(string open, string middle, string close, int depth, string expected)
    {
        string answer = AnswerOnSmallStack("SELECT " + Nested(open, middle, close, depth));

        Assert.AreEqual(expected, answer, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("SELECT * FROM ", "(SELECT * FROM ", "(SELECT 1)", ")", 1000)]
    [DataRow("SELECT 1 FROM ", "(", "(SELECT 1)", ")", 2400)]
    [DataRow("SELECT * FROM ", "(", "(SELECT 1)", " x)", 1000)]
    public void Execute_NestedFromClauses_Answers(string start, string open, string middle, string close, int depth)
    {
        string answer = AnswerOnSmallStack(start + Nested(open, middle, close, depth));

        Assert.AreEqual("1", answer, "Observed, sqlite3 3.50.4.");
    }

    /// <summary>
    /// Text nested past <c>SqlNestingLimits.MaximumLevels</c>. SQLite takes some of it and its shell crashes on some; here
    /// it is an error, in the words of SQLite's change log for its own parser's limit.
    /// </summary>
    [TestMethod]
    [DataRow("SELECT ", "(", "1", ")", DisplayName = "Parentheses")]
    [DataRow("SELECT ", "+", "1", "", DisplayName = "Unary plus")]
    [DataRow("SELECT ", "NOT ", "1", "", DisplayName = "NOT")]
    [DataRow("SELECT ", "abs(", "1", ")", DisplayName = "Calls")]
    [DataRow("SELECT ", "CASE WHEN 1 THEN ", "1", " END", DisplayName = "CASE")]
    [DataRow("SELECT ", "(SELECT ", "1", ")", DisplayName = "Subqueries")]
    [DataRow("SELECT ", "", "1", " COLLATE NOCASE", DisplayName = "COLLATE")]
    [DataRow("SELECT * FROM ", "(SELECT * FROM ", "(SELECT 1)", ")", DisplayName = "Subqueries in FROM")]
    [DataRow("SELECT * FROM ", "(", "(SELECT 1)", ")", DisplayName = "Parentheses in FROM")]
    [DataRow("SELECT * FROM ", "(SELECT 1 UNION ALL SELECT * FROM ", "(SELECT 1)", ")", DisplayName = "Compounds")]
    [DataRow("", "WITH t AS (", "SELECT 1", ") SELECT * FROM t", DisplayName = "WITH")]
    public void Execute_NestedPastEveryLimit_IsAnError(string start, string open, string middle, string close)
    {
        string answer = AnswerOnSmallStack(start + Nested(open, middle, close, 10_000));

        Assert.AreEqual(TooManyLevels, answer);
    }

    /// <summary>The deepest nesting this library takes still fits the stack it runs on, parsed and evaluated.</summary>
    [TestMethod]
    [DataRow("SELECT ", "(", "1", ")", 2490)]
    [DataRow("SELECT ", "+", "1", "", 2490)]
    [DataRow("SELECT ", "", "1", " COLLATE NOCASE", 2490)]
    [DataRow("SELECT 1=", "", "1", " COLLATE NOCASE", 2490)]
    [DataRow("SELECT * FROM ", "(SELECT * FROM ", "(SELECT 1)", ")", 2490)]
    [DataRow("SELECT * FROM ", "(SELECT DISTINCT * FROM ", "(SELECT 1)", " x WHERE 1 GROUP BY 1 ORDER BY 1)", 2490)]
    [DataRow("SELECT * FROM ", "(SELECT * FROM (SELECT 1 a) NATURAL JOIN ", "(SELECT 1 a)", ")", 1240)]
    [DataRow("SELECT * FROM ", "(SELECT 1 UNION SELECT * FROM ", "(SELECT 1)", ")", 1240)]
    [DataRow("", "WITH t AS (", "SELECT 1", ") SELECT * FROM t", 1240)]
    public void Execute_NestedToTheLastLevel_Answers(string start, string open, string middle, string close, int depth)
    {
        string answer = AnswerOnSmallStack(start + Nested(open, middle, close, depth));

        Assert.AreEqual("1", answer);
    }

    [TestMethod]
    public void Execute_CommonTablesReadingOneAnother_AnswersAndRefusesTooMany()
    {
        static string Chain(int length) =>
            "WITH t0 AS (SELECT 1)" + string.Concat(Enumerable.Range(1, length).Select(index => $", t{index} AS (SELECT * FROM t{index - 1})")) + $" SELECT * FROM t{length}";

        Assert.AreEqual(("1", TooManyLevels), (AnswerOnSmallStack(Chain(800)), AnswerOnSmallStack(Chain(3_000))));
    }

    [TestMethod]
    [DataRow(200, "no such table: missing")]
    [DataRow(201, "too many FROM clause terms, max: 200")]
    [DataRow(100_000, "too many FROM clause terms, max: 200")]
    public void Execute_LongJoin_IsRefusedPast200Terms(int terms, string expected)
    {
        string answer = AnswerOnSmallStack("SELECT 1 FROM " + string.Join(',', Enumerable.Repeat("missing", terms)));

        Assert.AreEqual(expected, answer, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("1+", "1", "", 10_000)]
    [DataRow("", "1", "+1", 1_000)]
    [DataRow("", "1", " AND 1", 10_000)]
    public void Execute_LongOperatorChain_IsTooLarge(string open, string middle, string close, int length)
    {
        string answer = AnswerOnSmallStack("SELECT " + Nested(open, middle, close, length));

        Assert.AreEqual(TooLarge, answer, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("CREATE TABLE u(a CHECK (1{0}))")]
    [DataRow("CREATE TABLE u(a DEFAULT (1{0}))")]
    [DataRow("INSERT INTO t VALUES (1{0})")]
    [DataRow("UPDATE t SET a = 1{0}")]
    [DataRow("DELETE FROM t WHERE 1{0}")]
    [DataRow("SELECT 1 GROUP BY 1{0}")]
    public void Execute_AnyStatement_TakesAnExpressionAtTheLimitAndNoDeeper(string statement)
    {
        string atTheLimit = AnswerOnSmallStack(statement.Replace("{0}", Nested("", "", "+1", 999), StringComparison.Ordinal));
        string pastIt = AnswerOnSmallStack(statement.Replace("{0}", Nested("", "", "+1", 1000), StringComparison.Ordinal));

        Assert.AreNotEqual(TooLarge, atTheLimit);
        Assert.AreEqual(TooLarge, pastIt, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    public void InsertRows_CheckAtTheLimit_IsEvaluated()
    {
        int written = OnSmallStack(() =>
        {
            SqlSession session = NewSession("CREATE TABLE t(a CHECK (a" + Nested("", "", "+1", 999) + "))");
            return session.InsertRows(new(null, "t"), ["a"], [[SqlValue.FromInteger(1)]]);
        });

        Assert.AreEqual(1, written);
    }

    private static string Nested(string open, string middle, string close, int depth) =>
        new StringBuilder().Insert(0, open, depth).Append(middle).Insert(open.Length * depth + middle.Length, close, depth).ToString();

    private static string AnswerOnSmallStack(string sql) => OnSmallStack(() =>
    {
        try
        {
            return RowsOf(NewSession("CREATE TABLE t(a)"), sql);
        }
        catch (SqlException error)
        {
            return error.Message;
        }
    });

    private static T OnSmallStack<T>(Func<T> work)
    {
        T result = default!;
        ExceptionDispatchInfo? thrown = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    result = work();
                }
                catch (Exception error)
                {
                    thrown = ExceptionDispatchInfo.Capture(error);
                }
            },
            1024 * 1024);
        thread.Start();
        thread.Join();
        thrown?.Throw();
        return result;
    }
}
