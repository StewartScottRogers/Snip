using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// The prefix operators <c>- + ~ NOT</c>: sqlite.org <c>lang_expr.html</c> section 2 ("The unary operator + is a no-op"),
/// SQLite 3.50.4 documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUnaryEvaluatorTests
{
    [TestMethod]
    [DataRow("+'abc'", "text:abc", DisplayName = "2: unary + returns its operand unchanged, text included")]
    [DataRow("+'1'", "text:1")]
    [DataRow("+NULL", "null")]
    [DataRow("+x'41'", "blob:X'41'")]
    [DataRow("~5", "integer:-6")]
    [DataRow("NOT 0", "integer:1")]
    [DataRow("NOT 5", "integer:0")]
    [DataRow("NOT NULL", "null", DisplayName = "2: NOT NULL is NULL")]
    [DataRow("NOT 'abc'", "integer:1", DisplayName = "14: 'abc' reads as false")]
    [DataRow("NOT '1x'", "integer:0", DisplayName = "14: '1english' reads as true")]
    public void Evaluate_PrefixOperator_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("-9223372036854775808", "integer:-9223372036854775808", DisplayName = "Observed: the negated literal 2^63 is -2^63, an INTEGER")]
    [DataRow("-(9223372036854775808)", "integer:-9223372036854775808")]
    [DataRow("-(+9223372036854775808)", "integer:-9223372036854775808", DisplayName = "Observed: through a unary +")]
    [DataRow("- -9223372036854775808", "real:9.22337203685478e+18")]
    [DataRow("9223372036854775808", "real:9.22337203685478e+18", DisplayName = "3: alone it is beyond 64 bits, a real")]
    [DataRow("-9223372036854775809", "real:-9.22337203685478e+18")]
    [DataRow("-9223372036854775808.0", "real:-9.22337203685478e+18")]
    [DataRow("-0xffffffffffffffff", "integer:1")]
    [DataRow("-0x7fffffffffffffff", "integer:-9223372036854775807")]
    [DataRow("-0x8000000000000001", "integer:9223372036854775807")]
    public void Evaluate_NegatedLiteral_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("-0x8000000000000000")]
    [DataRow("-(0x8000000000000000)")]
    [DataRow("-(-0x8000000000000000)")]
    public void Evaluate_NegatedHexMinimum_IsHexLiteralTooBig(string sql)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual("hex literal too big: -0x8000000000000000", message, "Observed, sqlite3 3.50.4.");
    }
}
