using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// <c>&amp; | &lt;&lt; &gt;&gt;</c> and prefix <c>~</c>: sqlite.org <c>lang_expr.html</c> section 2 ("Operators"),
/// SQLite 3.50.4 documentation. The page names the operators; the values are observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlBitwiseTests
{
    [TestMethod]
    [DataRow("6&3", "integer:2")]
    [DataRow("6|3", "integer:7")]
    [DataRow("1<<2", "integer:4")]
    [DataRow("1<<63", "integer:-9223372036854775808")]
    [DataRow("1<<64", "integer:0", DisplayName = "Observed: shifting 64 or more places leaves 0")]
    [DataRow("1<<-1", "integer:0", DisplayName = "Observed: a negative count shifts the other way")]
    [DataRow("8>>-1", "integer:16")]
    [DataRow("-8>>1", "integer:-4", DisplayName = "Observed: right shift keeps the sign")]
    [DataRow("-8>>64", "integer:-1", DisplayName = "Observed: a negative value shifted right 64 places is -1")]
    [DataRow("8>>64", "integer:0")]
    [DataRow("1<<'2'", "integer:4", DisplayName = "Observed: operands are cast to INTEGER")]
    [DataRow("2.9&3", "integer:2")]
    [DataRow("6&'x'", "integer:0")]
    [DataRow("1<<NULL", "null", DisplayName = "2: NULL operands give NULL")]
    [DataRow("NULL|1", "null")]
    [DataRow("-1>>-9223372036854775808", "integer:0", DisplayName = "A right shift by -2^63 is a left shift by 2^63 - 1")]
    public void Apply_BitwiseOperator_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("~5", "integer:-6")]
    [DataRow("~'5x'", "integer:-6")]
    [DataRow("~1.9", "integer:-2", DisplayName = "Observed: 1.9 casts to 1")]
    [DataRow("~-1.9", "integer:0")]
    [DataRow("~'abc'", "integer:-1")]
    [DataRow("~NULL", "null")]
    public void Complement_Operand_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }
}
