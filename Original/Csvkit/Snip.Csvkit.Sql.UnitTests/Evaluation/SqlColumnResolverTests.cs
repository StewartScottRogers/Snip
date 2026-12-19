using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Column references and the names SQLite reads as literals: sqlite.org <c>lang_expr.html</c> sections 9 and 14,
/// <c>quirks.html</c> section 8, SQLite 3.50.4 documentation. Messages are observed from the sqlite3 3.50.4 shell
/// (double-quoted strings with <c>.dbconfig dqs_dml on</c>, as CPython's build allows them).
/// </summary>
[TestClass]
public sealed class SqlColumnResolverTests
{
    [TestMethod]
    [DataRow("a", "integer:5")]
    [DataRow("t.a", "text:qualified")]
    [DataRow("TRUE", "integer:1", DisplayName = "14: TRUE is 1 when no column has the name")]
    [DataRow("false", "integer:0")]
    [DataRow("\"nosuch\"", "text:nosuch", DisplayName = "quirks 8: a double-quoted name no column has is a string")]
    [DataRow("\"true\"", "text:true", DisplayName = "Observed: a double-quoted \"true\" is the string")]
    public void Evaluate_Name_ResolvesAsSqlite(string sql, string expected)
    {
        FakeEvaluationScope scope = new FakeEvaluationScope()
            .WithColumn("a", SqlValue.FromInteger(5), SqlAffinity.Integer)
            .WithColumn("t.a", SqlValue.FromText("qualified"), SqlAffinity.Text);

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("nosuch", "no such column: nosuch")]
    [DataRow("t.nosuch", "no such column: t.nosuch")]
    [DataRow("main.t.nosuch", "no such column: main.t.nosuch")]
    [DataRow("t.true", "no such column: t.true")]
    [DataRow("t.\"x\"", "no such column: t.x")]
    public void Evaluate_UnknownName_IsNoSuchColumn(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
