using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// The lexer: white space, positions, the end of input and SQLite's error for a token it does not recognize. Token
/// shapes are from sqlite.org's SQLite 3.50.4 documentation (<c>lang_expr.html</c> sections 2 to 4,
/// <c>lang_keywords.html</c>, <c>lang_comment.html</c>). No documentation page words the error, and no SQLite binary is
/// pinned, so each message was observed from the sqlite3 3.50.4 command-line shell (<c>unrecognized token: "@"</c>);
/// Python's sqlite3 raises the same text.
/// </summary>
[TestClass]
public sealed class SqlLexerTests
{
    [TestMethod]
    public void Tokenize_AStatement_GivesEachTokenItsOffset()
    {
        IReadOnlyList<SqlToken> tokens = SqlLexer.Tokenize("select a, 'b'");

        SqlToken[] expected =
        [
            new(SqlTokenKind.Keyword, "select", "SELECT", 0),
            new(SqlTokenKind.Identifier, "a", "a", 7),
            new(SqlTokenKind.Punctuation, ",", ",", 8),
            new(SqlTokenKind.String, "'b'", "b", 10),
            new(SqlTokenKind.EndOfInput, string.Empty, string.Empty, 13),
        ];
        CollectionAssert.AreEqual(expected, tokens.ToArray());
    }

    [TestMethod]
    public void Tokenize_SpaceTabNewlineFormFeedAndReturn_SeparateTokens()
    {
        string description = LexedTokens.Describe(" 1\t2\n3\f4\r5 ");

        Assert.AreEqual("Integer:1 Integer:2 Integer:3 Integer:4 Integer:5", description);
    }

    [TestMethod]
    [DataRow("", DisplayName = "Empty text")]
    [DataRow(" \t\r\n", DisplayName = "Only white space")]
    public void Tokenize_NoTokens_GivesOnlyTheEnd(string sql)
    {
        IReadOnlyList<SqlToken> tokens = SqlLexer.Tokenize(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.EndOfInput, string.Empty, string.Empty, sql.Length), tokens.Single());
    }

    [TestMethod]
    public void Next_AfterTheEnd_GivesTheEndAgain()
    {
        SqlLexer lexer = new("1");
        lexer.Next();
        SqlToken first = lexer.Next();

        SqlToken second = lexer.Next();

        Assert.AreEqual(first, second);
        Assert.AreEqual(SqlTokenKind.EndOfInput, second.Kind);
    }

    [TestMethod]
    public void Next_BeforeAnUnrecognizedToken_YieldsTheTokensBeforeIt()
    {
        SqlLexer lexer = new("select 1 = = @");
        string[] before = [lexer.Next().Text, lexer.Next().Text, lexer.Next().Text, lexer.Next().Text];

        SqlException exception = Assert.ThrowsExactly<SqlException>(() => lexer.Next());

        CollectionAssert.AreEqual(new[] { "select", "1", "=", "=" }, before, "A parser that stops at a syntax error never asks for the @.");
        Assert.AreEqual("unrecognized token: \"@\"", exception.Message);
    }

    [TestMethod]
    public void Constructor_NullText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlLexer(null!));
    }

    [TestMethod]
    [DataRow("select @", "@", DisplayName = "@ with no name (section 4)")]
    [DataRow("select :", ":", DisplayName = ": with no name (section 4)")]
    [DataRow("select #", "#", DisplayName = "# with no name")]
    [DataRow("select $", "$", DisplayName = "$ with no name (section 4)")]
    [DataRow("select $::", "$::", DisplayName = "$ with :: but no name character")]
    [DataRow("select $(a)", "$", DisplayName = "A suffix needs a name before it")]
    [DataRow("select $a::b(c d)", "$a::b(c", DisplayName = "The suffix holds no whitespace (section 4)")]
    [DataRow("select $a(b c)", "$a(b", DisplayName = "White space in the suffix ends the token")]
    [DataRow("select $a(;", "$a(;", DisplayName = "A suffix never closed")]
    [DataRow("select 1 ! 2", "!", DisplayName = "! is only an operator as != (section 2)")]
    [DataRow("select 1 ^ 2", "^", DisplayName = "^ is no operator (section 2)")]
    [DataRow("select 1 { 2", "{", DisplayName = "{ is no token")]
    [DataRow("select \\", "\\", DisplayName = "\\ is no token")]
    [DataRow("select\v1", "\v", DisplayName = "A vertical tab is not white space")]
    public void Tokenize_AnUnrecognizedCharacter_ThrowsSqlitesMessage(string sql, string token)
    {
        SqlException exception = Assert.ThrowsExactly<SqlException>(() => SqlLexer.Tokenize(sql));

        Assert.AreEqual($"unrecognized token: \"{token}\"", exception.Message);
    }

    [TestMethod]
    [DataRow("select 'abc", "'abc", DisplayName = "An unterminated string runs to the end of input (section 3)")]
    [DataRow("select 'abc;", "'abc;", DisplayName = "An unterminated string takes the semicolon")]
    [DataRow("select 'a\nb", "'a\nb", DisplayName = "An unterminated string spans lines")]
    [DataRow("select ''''';", "''''';", DisplayName = "Doubled quotes leave the last quote open")]
    [DataRow("select '\u65E5\u672C;", "'\u65E5\u672C;", DisplayName = "An unterminated string of non-ASCII text")]
    [DataRow("select \"abc;", "\"abc;", DisplayName = "An unterminated double-quoted identifier (lang_keywords.html)")]
    [DataRow("select [abc;", "[abc;", DisplayName = "An unterminated bracketed identifier (lang_keywords.html)")]
    [DataRow("select `abc;", "`abc;", DisplayName = "An unterminated grave-accent identifier (lang_keywords.html)")]
    [DataRow("select 1 `;", "`;", DisplayName = "A lone grave accent")]
    [DataRow("select x'ab", "x'ab", DisplayName = "An unterminated BLOB literal (section 3)")]
    public void Tokenize_AnUnterminatedQuote_ThrowsSqlitesMessageWithTheRestOfTheText(string sql, string token)
    {
        SqlException exception = Assert.ThrowsExactly<SqlException>(() => SqlLexer.Tokenize(sql));

        Assert.AreEqual($"unrecognized token: \"{token}\"", exception.Message);
    }

    [TestMethod]
    [DataRow("select x'abc'", "x'abc'", DisplayName = "A BLOB with an odd number of digits (section 3: hexadecimal data)")]
    [DataRow("select x'4'", "x'4'", DisplayName = "A BLOB with one digit")]
    [DataRow("select x'zz'", "x'zz'", DisplayName = "A BLOB with non-hexadecimal characters")]
    [DataRow("select x'a b'", "x'a b'", DisplayName = "A BLOB with a space")]
    [DataRow("select 1abc", "1abc", DisplayName = "A name character right after a number")]
    [DataRow("select 1e5x", "1e5x", DisplayName = "A name character right after an exponent")]
    [DataRow("select 1e", "1e", DisplayName = "An exponent with no digit")]
    [DataRow("select 1e+", "1e", DisplayName = "An exponent sign with no digit ends before the sign")]
    [DataRow("select 1.5e", "1.5e", DisplayName = "A fraction then an exponent with no digit")]
    [DataRow("select 1.5e-", "1.5e", DisplayName = "A fraction then an exponent sign with no digit")]
    [DataRow("select 0x", "0x", DisplayName = "0x with no hexadecimal digit")]
    [DataRow("select 0xg", "0xg", DisplayName = "0x then a non-hexadecimal letter")]
    [DataRow("select 0x_", "0x_", DisplayName = "0x then a separator")]
    [DataRow("select 0x_1", "0x_1", DisplayName = "A separator before the first hexadecimal digit")]
    [DataRow("select 0x1__f", "0x1__f", DisplayName = "Two separators in a hexadecimal literal")]
    [DataRow("select 0x1_", "0x1_", DisplayName = "A trailing separator in a hexadecimal literal")]
    [DataRow("select 0x1fg", "0x1fg", DisplayName = "A name character after a hexadecimal literal")]
    [DataRow("select 1__0", "1__0", DisplayName = "A single extra underscore only (section 3)")]
    [DataRow("select 1_", "1_", DisplayName = "A separator must be between two digits")]
    [DataRow("select 1_.5", "1_.5", DisplayName = "A separator before the point")]
    [DataRow("select 1._5", "1._5", DisplayName = "A separator after the point")]
    [DataRow("select 1_e5", "1_e5", DisplayName = "A separator before the exponent")]
    [DataRow("select 1e5_", "1e5_", DisplayName = "A trailing separator in the exponent")]
    [DataRow("select 1e_5", "1e_5", DisplayName = "A separator between the e and the exponent's digits")]
    [DataRow("select 1e+_5", "1e", DisplayName = "A separator after the exponent's sign ends before the sign")]
    public void Tokenize_AMalformedLiteral_ThrowsSqlitesMessage(string sql, string token)
    {
        SqlException exception = Assert.ThrowsExactly<SqlException>(() => SqlLexer.Tokenize(sql));

        Assert.AreEqual($"unrecognized token: \"{token}\"", exception.Message);
    }
}
