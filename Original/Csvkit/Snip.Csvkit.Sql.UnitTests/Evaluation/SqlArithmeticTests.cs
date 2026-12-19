using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// <c>+ - * / %</c> and prefix <c>-</c>: sqlite.org <c>lang_expr.html</c> section 2 ("Operators"), SQLite 3.50.4
/// documentation. Rows the page does not answer say "observed" (sqlite3 3.50.4 shell).
/// </summary>
[TestClass]
public sealed class SqlArithmeticTests
{
    [TestMethod]
    [DataRow("1+2", "integer:3", DisplayName = "2: integer arithmetic when both operands are integers")]
    [DataRow("7-10", "integer:-3")]
    [DataRow("6*7", "integer:42")]
    [DataRow("-7/2", "integer:-3", DisplayName = "2: integer divide truncates toward zero")]
    [DataRow("1/2.0", "real:0.5", DisplayName = "2: floating point when either operand is real")]
    [DataRow("4/2.0", "real:2.0")]
    [DataRow("1.5+1", "real:2.5")]
    [DataRow("9223372036854775807+1", "real:9.22337203685478e+18", DisplayName = "2: integer overflow gives a real")]
    [DataRow("-9223372036854775807-2", "real:-9.22337203685478e+18", DisplayName = "2: subtraction overflow gives a real")]
    [DataRow("9223372036854775807*2", "real:1.84467440737096e+19", DisplayName = "2: multiplication overflow gives a real")]
    [DataRow("-9223372036854775808/-1", "real:9.22337203685478e+18", DisplayName = "Observed: the one overflowing integer division gives a real")]
    [DataRow("4294967296*-2147483648", "integer:-9223372036854775808", DisplayName = "Observed: a product of exactly -2^63 stays an integer")]
    [DataRow("5/0", "null", DisplayName = "Observed: integer division by zero is NULL")]
    [DataRow("5.0/0", "null", DisplayName = "Observed: real division by zero is NULL")]
    [DataRow("5/0.0", "null", DisplayName = "Observed: division by a real zero is NULL")]
    [DataRow("1e308*10-1e308*10", "null", DisplayName = "Observed: Inf - Inf is NULL")]
    [DataRow("1e308*10", "real:Inf")]
    [DataRow("NULL+1", "null", DisplayName = "2: operators evaluate to NULL when any operand is NULL")]
    [DataRow("1*NULL", "null")]
    public void Apply_ArithmeticOperator_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("7%2", "integer:1")]
    [DataRow("-7%2", "integer:-1", DisplayName = "Observed: the remainder takes the dividend's sign")]
    [DataRow("7%-2", "integer:1")]
    [DataRow("5%0", "null", DisplayName = "Observed: % by zero is NULL")]
    [DataRow("5%0.5", "null", DisplayName = "2: % casts its operands to INTEGER, so 0.5 is 0 and the result NULL")]
    [DataRow("5.5%2", "real:1.0", DisplayName = "Observed: a real operand makes the remainder a real")]
    [DataRow("'5.5'%2", "real:1.0", DisplayName = "Observed: text read as a real does the same")]
    [DataRow("-7.5%2", "real:-1.0")]
    [DataRow("7%2.0", "real:1.0")]
    [DataRow("1e300%7", "real:0.0", DisplayName = "Observed: 1e300 casts to 9223372036854775807, a multiple of 7")]
    [DataRow("-9223372036854775808%-1", "integer:0", DisplayName = "Observed: -2^63 % -1 is 0")]
    [DataRow("NULL%2", "null")]
    public void Apply_Remainder_CastsBothOperandsToInteger(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("'12abc'+1", "integer:13", DisplayName = "Observed: text is read by its numeric prefix")]
    [DataRow("'abc'+1", "integer:1", DisplayName = "Observed: text with no numeric prefix is 0")]
    [DataRow("' 12 '+1", "integer:13", DisplayName = "Observed: leading white space is skipped")]
    [DataRow("'\v12'+0", "integer:12", DisplayName = "Observed: a leading vertical tab is white space too")]
    [DataRow("'1e2'+0", "real:100.0", DisplayName = "Observed: an exponent makes a real")]
    [DataRow("'1.0'+0", "real:1.0", DisplayName = "Observed: a whole real read from text stays real")]
    [DataRow("'0x10'+0", "integer:0", DisplayName = "3: hexadecimal text stops at the x")]
    [DataRow("x'3132'+1", "integer:13", DisplayName = "Observed: a BLOB is read as its text")]
    [DataRow("'1.5x'*2", "real:3.0")]
    [DataRow("'-'+0", "integer:0")]
    [DataRow("'.5'+0", "real:0.5")]
    [DataRow("'5.'+0", "real:5.0")]
    [DataRow("'+3'+0", "integer:3")]
    [DataRow("'1e'+0", "integer:1", DisplayName = "Observed: an exponent without digits is not part of the number")]
    [DataRow("'1e+'+0", "integer:1")]
    [DataRow("'9223372036854775808'+0", "real:9.22337203685478e+18", DisplayName = "Observed: an integer beyond 64 bits is a real")]
    [DataRow("'-0'+0", "integer:0")]
    [DataRow("'1e400'+0", "real:Inf")]
    [DataRow("'1_000'+0", "integer:1", DisplayName = "Observed: digit separators belong only to literals")]
    [DataRow("x''+0", "integer:0")]
    public void Apply_TextOperand_ReadsItsNumericPrefix(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("-5", "integer:-5")]
    [DataRow("-1.5", "real:-1.5")]
    [DataRow("-'3'", "integer:-3", DisplayName = "Observed: negating text reads its numeric prefix")]
    [DataRow("-'abc'", "integer:0")]
    [DataRow("-x'31'", "integer:-1")]
    [DataRow("-NULL", "null")]
    [DataRow("-(-9223372036854775808)", "real:9.22337203685478e+18", DisplayName = "Observed: negating -2^63 overflows to a real")]
    [DataRow("-'9223372036854775808'", "real:-9.22337203685478e+18")]
    public void Negate_Operand_MatchesSqlite(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }
}
