using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// Numeric literals (sqlite.org <c>lang_expr.html</c> section 3, "Literal Values", the numeric-literal diagram), SQLite 3.50.4.
/// Rows marked "observed" were run through the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlNumberScannerTests
{
    [TestMethod]
    [DataRow("1", "1", SqlTokenKind.Integer, DisplayName = "Digits make an integer")]
    [DataRow("0", "0", SqlTokenKind.Integer, DisplayName = "A zero alone")]
    [DataRow("0.5", "0.5", SqlTokenKind.Real, DisplayName = "A zero then a point is not hexadecimal")]
    [DataRow("1_000_000", "1000000", SqlTokenKind.Integer, DisplayName = "One underscore between two digits is ignored (3.46.0)")]
    [DataRow("12345678901234567890", "12345678901234567890", SqlTokenKind.Integer, DisplayName = "Range is not the lexer's question: the token is integer-shaped")]
    [DataRow("1.5", "1.5", SqlTokenKind.Real, DisplayName = "A decimal point makes a floating point literal")]
    [DataRow("1.", "1.", SqlTokenKind.Real, DisplayName = "Digits after the point are optional")]
    [DataRow(".5", ".5", SqlTokenKind.Real, DisplayName = "A literal may start with the point")]
    [DataRow("1e5", "1e5", SqlTokenKind.Real, DisplayName = "An exponentiation clause makes a floating point literal")]
    [DataRow("1E+5", "1E+5", SqlTokenKind.Real, DisplayName = "E in either case, with a plus sign")]
    [DataRow("1.5e-3", "1.5e-3", SqlTokenKind.Real, DisplayName = "A minus sign in the exponent")]
    [DataRow("1.e5", "1.e5", SqlTokenKind.Real, DisplayName = "A point then an exponent")]
    [DataRow("1.5_5", "1.55", SqlTokenKind.Real, DisplayName = "Separators in the fraction")]
    [DataRow("1.5e3_0", "1.5e30", SqlTokenKind.Real, DisplayName = "Separators in the exponent")]
    [DataRow("0x1F", "0x1F", SqlTokenKind.HexInteger, DisplayName = "0x and hexadecimal digits")]
    [DataRow("0X1f", "0X1f", SqlTokenKind.HexInteger, DisplayName = "0X in upper case")]
    [DataRow("0x1_f", "0x1f", SqlTokenKind.HexInteger, DisplayName = "Separators between hexadecimal digits")]
    [DataRow("0x1e5", "0x1e5", SqlTokenKind.HexInteger, DisplayName = "An e in a hexadecimal literal is a digit")]
    public void Tokenize_ANumericLiteral_IsANumberWithoutSeparators(string sql, string value, SqlTokenKind kind)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(kind, sql, value, 0), token);
    }

    [TestMethod]
    [DataRow("1.2.3", "Real:1.2 Real:.3", DisplayName = "A second point starts another number (observed: near \".3\": syntax error)")]
    [DataRow("1-->2", "Integer:1 Comment:-->2", DisplayName = "A minus does not join a number")]
    public void Tokenize_NumbersBesideOtherTokens_SplitsThem(string sql, string expected)
    {
        string description = LexedTokens.Describe(sql);

        Assert.AreEqual(expected, description);
    }
}
