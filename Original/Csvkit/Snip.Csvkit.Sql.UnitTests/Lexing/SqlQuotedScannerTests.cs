using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// Quoted tokens: string literals and BLOB literals (sqlite.org <c>lang_expr.html</c> section 3, "Literal Values") and
/// quoted identifiers (<c>lang_keywords.html</c>, "four ways of quoting keywords"), SQLite 3.50.4. Rows marked "observed"
/// were run through the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlQuotedScannerTests
{
    [TestMethod]
    [DataRow("'abc'", "abc", DisplayName = "A string constant is enclosed in single quotes")]
    [DataRow("'a''b'", "a'b", DisplayName = "Two single quotes in a row stand for one")]
    [DataRow("''", "", DisplayName = "An empty string")]
    [DataRow("'a\\nb'", "a\\nb", DisplayName = "Backslash escapes are not supported")]
    [DataRow("'select'", "select", DisplayName = "A keyword in single quotes is a string literal")]
    [DataRow("'a\nb'", "a\nb", DisplayName = "A string may span lines")]
    public void Tokenize_AStringLiteral_IsAStringWithoutQuotes(string sql, string value)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.String, sql, value, 0), token);
    }

    [TestMethod]
    [DataRow("\"select\"", "select", DisplayName = "A keyword in double quotes is an identifier")]
    [DataRow("\"a\"\"b\"", "a\"b", DisplayName = "Doubled double quotes stand for one (observed: no such column: \"a\"b\")")]
    [DataRow("\"\"", "", DisplayName = "An empty double-quoted identifier")]
    [DataRow("`select`", "select", DisplayName = "A keyword in grave accents is an identifier")]
    [DataRow("`a``b`", "a`b", DisplayName = "Doubled grave accents stand for one (observed: no such column: a`b)")]
    [DataRow("[select]", "select", DisplayName = "A keyword in square brackets is an identifier")]
    [DataRow("[a b]", "a b", DisplayName = "Brackets may hold spaces")]
    [DataRow("[a\"b`c]", "a\"b`c", DisplayName = "Brackets hold other quotes as they are")]
    [DataRow("[]", "", DisplayName = "Empty brackets (observed: no such column: )")]
    public void Tokenize_AQuotedIdentifier_IsAnIdentifierWithoutQuotes(string sql, string value)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Identifier, sql, value, 0), token);
    }

    [TestMethod]
    [DataRow("X'53514C697465'", "53514C697465", DisplayName = "The documented example, X'53514C697465'")]
    [DataRow("x'abCD'", "abCD", DisplayName = "A lower-case x and mixed-case digits")]
    [DataRow("x''", "", DisplayName = "An empty BLOB")]
    public void Tokenize_ABlobLiteral_IsABlobValuedAsItsDigits(string sql, string value)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Blob, sql, value, 0), token);
    }

    [TestMethod]
    public void Tokenize_AnXSpaceAndAString_IsANameThenAString()
    {
        string description = LexedTokens.Describe("x 'ab'");

        Assert.AreEqual("Identifier:x String:ab", description, "A BLOB's x is followed at once by its quote.");
    }

    [TestMethod]
    public void Tokenize_TwoBracketsClosingOne_EndsTheIdentifierAtTheFirst()
    {
        SqlLexer lexer = new("[a]]b]");
        SqlToken identifier = lexer.Next();

        SqlException exception = Assert.ThrowsExactly<SqlException>(() => lexer.Next());

        Assert.AreEqual(new SqlToken(SqlTokenKind.Identifier, "[a]", "a", 0), identifier);
        Assert.AreEqual("unrecognized token: \"]\"", exception.Message, "A bracket is never doubled (observed).");
    }
}
