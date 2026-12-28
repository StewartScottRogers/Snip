using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// Operators (sqlite.org <c>lang_expr.html</c> section 2, "Operators, and Parse-Affecting Attributes"), punctuation and
/// comments (<c>lang_comment.html</c>, "SQL Comment Syntax"), SQLite 3.50.4. Rows marked "observed" were run through the
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSymbolScannerTests
{
    [TestMethod]
    [DataRow("~")]
    [DataRow("+")]
    [DataRow("-")]
    [DataRow("||")]
    [DataRow("->")]
    [DataRow("->>")]
    [DataRow("*")]
    [DataRow("/")]
    [DataRow("%")]
    [DataRow("&")]
    [DataRow("|")]
    [DataRow("<<")]
    [DataRow(">>")]
    [DataRow("<")]
    [DataRow(">")]
    [DataRow("<=")]
    [DataRow(">=")]
    [DataRow("=")]
    [DataRow("==")]
    [DataRow("<>")]
    [DataRow("!=")]
    public void Tokenize_AnOperator_IsAnOperator(string sql)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Operator, sql, sql, 0), token);
    }

    [TestMethod]
    [DataRow("(")]
    [DataRow(")")]
    [DataRow(",")]
    [DataRow(";")]
    [DataRow(".")]
    public void Tokenize_Punctuation_IsPunctuation(string sql)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Punctuation, sql, sql, 0), token);
    }

    [TestMethod]
    [DataRow("1 < > 2", "Integer:1 Operator:< Operator:> Integer:2", DisplayName = "An operator holds no white space (observed: near \">\")")]
    [DataRow("1|-2", "Integer:1 Operator:| Operator:- Integer:2", DisplayName = "| then - (observed: -1)")]
    [DataRow("a.b", "Identifier:a Punctuation:. Identifier:b", DisplayName = "A dot not followed by a digit is punctuation")]
    public void Tokenize_SymbolsBesideOtherTokens_SplitsThem(string sql, string expected)
    {
        string description = LexedTokens.Describe(sql);

        Assert.AreEqual(expected, description);
    }

    [TestMethod]
    [DataRow("-- c\n", DisplayName = "-- up to and including the next newline")]
    [DataRow("-- c", DisplayName = "-- until the end of input")]
    [DataRow("/* a */", DisplayName = "/* up to and including the next */")]
    [DataRow("/**/", DisplayName = "An empty block comment")]
    [DataRow("/* a\nb */", DisplayName = "C-style comments can span multiple lines")]
    [DataRow("/* a", DisplayName = "/* until the end of input")]
    [DataRow("/*/ 2;", DisplayName = "The opening star does not close the comment (observed)")]
    [DataRow("/* /* a */", DisplayName = "Comments do not nest")]
    public void Tokenize_AComment_IsACommentValuedAsWritten(string sql)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Comment, sql, sql, 0), token);
    }

    [TestMethod]
    public void Tokenize_ALineComment_EndsAfterItsNewline()
    {
        string description = LexedTokens.Describe("1 -- c\n+ 2 /* d */ * 3");

        Assert.AreEqual("Integer:1 Comment:-- c\n Operator:+ Integer:2 Comment:/* d */ Operator:* Integer:3", description);
    }
}
