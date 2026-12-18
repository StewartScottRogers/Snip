using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Literal values: sqlite.org <c>lang_expr.html</c> section 3, SQLite 3.50.4 documentation. Rows marked observed come
/// from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlLiteralEvaluatorTests
{
    [TestMethod]
    [DataRow("NULL", "null")]
    [DataRow("42", "integer:42")]
    [DataRow("1_000", "integer:1000", DisplayName = "3: underscores between digits are ignored")]
    [DataRow("9223372036854775807", "integer:9223372036854775807")]
    [DataRow("9223372036854775808", "real:9.22337203685478e+18", DisplayName = "3: greater than 2^63 - 1 is a floating point literal")]
    [DataRow("1.5", "real:1.5")]
    [DataRow("1e1_0", "real:10000000000.0")]
    [DataRow("1e400", "real:Inf")]
    [DataRow("0x1F", "integer:31")]
    [DataRow("0X1f", "integer:31")]
    [DataRow("0x8000000000000000", "integer:-9223372036854775808", DisplayName = "3: 0x8000000000000000 means -9223372036854775808")]
    [DataRow("0xffffffffffffffff", "integer:-1")]
    [DataRow("0x00000000000000001", "integer:1", DisplayName = "Observed: leading zeros are not significant")]
    [DataRow("0x0", "integer:0")]
    [DataRow("'it''s'", "text:it's")]
    [DataRow("x'0A1b'", "blob:X'0A1B'")]
    public void Evaluate_Literal_IsItsValue(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void Evaluate_HexLiteralOverSixteenDigits_IsHexLiteralTooBig()
    {
        string message = ErrorOf("0x1ffffffffffffffff");

        Assert.AreEqual("hex literal too big: 0x1ffffffffffffffff", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("CURRENT_TIME", "text:05:09:05")]
    [DataRow("CURRENT_DATE", "text:2026-12-18")]
    [DataRow("CURRENT_TIMESTAMP", "text:2026-12-18 05:09:05")]
    public void Evaluate_CurrentTimeKeyword_IsTheStatementTimeInUtc(string sql, string expected)
    {
        FakeEvaluationScope scope = new() { StatementTime = new DateTimeOffset(2026, 12, 18, 7, 9, 5, TimeSpan.FromHours(2)) };

        string value = Describe(sql, scope);

        Assert.AreEqual(expected, value, "lang_createtable 3.2: HH:MM:SS, YYYY-MM-DD and YYYY-MM-DD HH:MM:SS, in UTC.");
    }
}
