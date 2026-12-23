using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.UnitTests.Functions.Registry;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// Names checked before any row is read, so the error comes over an empty table too, in the order SQLite checks the
/// clauses: every row observed from the sqlite3 3.50.4 shell (the pages give neither the texts nor the order).
/// </summary>
[TestClass]
public sealed class SqlReferenceCheckTests
{
    [TestMethod]
    [DataRow("SELECT c FROM t", "no such column: c")]
    [DataRow("SELECT x.c FROM t", "no such column: x.c")]
    [DataRow("SELECT t.c FROM t", "no such column: t.c")]
    [DataRow("SELECT main.t.c FROM t", "no such column: main.t.c")]
    [DataRow("SELECT a", "no such column: a", DisplayName = "No FROM")]
    [DataRow("SELECT t.a FROM t AS x", "no such column: t.a", DisplayName = "An alias hides the table's name")]
    [DataRow("SELECT main.t.a FROM t AS x", "no such column: main.t.a")]
    [DataRow("SELECT t.a FROM (t) AS x", "no such column: t.a")]
    [DataRow("SELECT temp.t.a FROM t", "no such column: temp.t.a", DisplayName = "Another schema")]
    [DataRow("SELECT x.a FROM (SELECT 1 a)", "no such column: x.a", DisplayName = "A subquery without a name")]
    [DataRow("SELECT main.x.a FROM (SELECT 1 a) x", "no such column: main.x.a", DisplayName = "A schema reaches no subquery")]
    [DataRow("SELECT nope FROM e", "no such column: nope", DisplayName = "Over no rows")]
    [DataRow("SELECT a+1 AS x, x+1 AS y FROM t", "no such column: x", DisplayName = "A result column reaches no alias")]
    [DataRow("SELECT a AS x FROM t WHERE t.x = 1", "no such column: t.x")]
    [DataRow("SELECT t.b FROM (SELECT * FROM t JOIN u ON t.b=u.b) AS x", "no such column: t.b")]
    public void Check_UnknownColumn_IsNoSuchColumn(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT nofunc(1) FROM t WHERE 0", "no such function: nofunc")]
    [DataRow("SELECT abs(1,2) FROM t WHERE 0", "wrong number of arguments to function abs()")]
    [DataRow("SELECT abs(nocol) FROM t WHERE 0", "no such column: nocol")]
    [DataRow("SELECT nofunc(nocol) FROM t", "no such column: nocol", DisplayName = "Arguments before the function")]
    [DataRow("SELECT a FROM t WHERE count(*) > 0", "misuse of aggregate function count()")]
    [DataRow("SELECT a FROM t WHERE max(a) > 0", "misuse of aggregate function max()")]
    [DataRow("SELECT a FROM t JOIN u ON count(*)", "misuse of aggregate function count()")]
    [DataRow("SELECT abs(*) FROM t", "wrong number of arguments to function abs()", DisplayName = "A scalar with a star")]
    [DataRow("SELECT timediff(*) FROM t WHERE 0", "wrong number of arguments to function timediff()", DisplayName = "A date and time function with a star that takes two arguments")]
    [DataRow("SELECT count(a, a) FROM t", "wrong number of arguments to function count()")]
    public void Check_BadCall_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT x FROM t WHERE y", "no such column: x", DisplayName = "Result columns before WHERE")]
    [DataRow("SELECT a FROM t WHERE y ORDER BY z", "no such column: y", DisplayName = "WHERE before ORDER BY")]
    [DataRow("SELECT a FROM t ORDER BY z LIMIT w", "no such column: w", DisplayName = "LIMIT before ORDER BY")]
    [DataRow("SELECT a FROM v WHERE y LIMIT w", "no such column: w", DisplayName = "LIMIT before WHERE")]
    [DataRow("SELECT x FROM t JOIN u ON y", "no such column: x", DisplayName = "Result columns before ON")]
    [DataRow("SELECT a FROM t JOIN u ON y WHERE z", "no such column: z", DisplayName = "WHERE before ON")]
    [DataRow("SELECT a FROM t LEFT JOIN u ON y WHERE z", "no such column: z")]
    [DataRow("SELECT a FROM t JOIN u ON y JOIN u AS u2 ON z", "no such column: y", DisplayName = "ON clauses left to right")]
    [DataRow("SELECT a FROM t JOIN u ON y ORDER BY q", "no such column: y", DisplayName = "ON before ORDER BY")]
    [DataRow("SELECT a FROM t JOIN u USING (b) WHERE z", "no such column: z")]
    [DataRow("SELECT a FROM t WHERE x = 1 ORDER BY count(*)", "no such column: x")]
    public void Check_TwoBadNames_ReportsTheFirstSqliteChecks(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT a+1 AS x FROM t WHERE x > 2", "'x'\n3", DisplayName = "WHERE reaches an alias")]
    [DataRow("SELECT a+1 AS X FROM t WHERE x = 2", "'X'\n2", DisplayName = "Without regard to case")]
    [DataRow("SELECT b AS a FROM t WHERE a = 1", "'a'\n'x'", DisplayName = "After the FROM columns")]
    [DataRow("SELECT t.a AS q FROM t JOIN u ON q = 1", "'q'\n1\n1\n1", DisplayName = "ON reaches an alias")]
    [DataRow("SELECT b AS a FROM v WHERE a || '' = '3'", "'a'\n'p'")]
    [DataRow("SELECT \"zz\" FROM t WHERE \"zz\" = 'zz' LIMIT 1", "'\"zz\"'\n'zz'", DisplayName = "A double-quoted string that is no column")]
    [DataRow("SELECT true, false FROM e", "'true','false'")]
    public void Check_NameAnAliasOrLiteral_Resolves(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Check_BuiltInScalar_NeedsNoGroup()
    {
        string result = Show("SELECT abs(a) FROM t");

        Assert.AreEqual("'abs(a)'\n1\n2\nNULL", result);
    }

    [TestMethod]
    [DataRow("SELECT f(a, b) FROM t LIMIT 1", "'f(a, b)'\n2", DisplayName = "A scalar taking any count, with no aggregate of that count")]
    [DataRow("SELECT g(a) FROM t LIMIT 1", "'g(a)'\n1", DisplayName = "A scalar taking any count, with no aggregate")]
    public void Check_ScalarCall_NeedsNoGroup(string sql, string expected)
    {
        string result = Show(sql, WithFakeFunctions());

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Check_AggregateOfExactCountBesideScalarOfAny_IsTheAggregate()
    {
        string message = ErrorOf("SELECT f(a) FROM t", WithFakeFunctions());

        Assert.AreEqual(SqlCorePlan.GroupingNotSupported, message, "lang_expr.html section 15: max(x) is the aggregate.");
    }

    private static SqlSelectEnvironment WithFakeFunctions()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new FakeScalarFunction("f", SqlFunctionRegistry.AnyArgumentCount));
        functions.Add(new FakeAggregateFunction("f", 1));
        functions.Add(new FakeScalarFunction("g", SqlFunctionRegistry.AnyArgumentCount));
        return Environment() with { Functions = functions };
    }
}
