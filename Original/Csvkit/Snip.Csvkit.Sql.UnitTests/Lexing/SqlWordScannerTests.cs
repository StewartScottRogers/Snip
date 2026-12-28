using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// Bare names: keywords and identifiers (sqlite.org <c>lang_keywords.html</c>, SQLite 3.50.4). Rows marked "observed" were
/// run through the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlWordScannerTests
{
    [TestMethod]
    [DataRow("select", "SELECT", DisplayName = "A keyword is valued in upper case")]
    [DataRow("SeLeCt", "SELECT", DisplayName = "Keywords match without regard to case")]
    [DataRow("without", "WITHOUT", DisplayName = "The last listed keyword")]
    public void Tokenize_AKeyword_IsAKeywordInUpperCase(string sql, string value)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Keyword, sql, value, 0), token);
    }

    [TestMethod]
    [DataRow("selectx", DisplayName = "A name longer than a keyword")]
    [DataRow("_a1$b", DisplayName = "Underscore, digits and dollar signs are name characters")]
    [DataRow("x", DisplayName = "An x not followed by a quote is a name")]
    [DataRow("\u65E5\u672C", DisplayName = "Non-ASCII characters are name characters")]
    [DataRow("select\u00A01", DisplayName = "A no-break space is a name character, not white space (observed: no such column)")]
    [DataRow("\u0131nsert", DisplayName = "Only ASCII letters fold, so a dotless i makes a name")]
    public void Tokenize_ABareName_IsAnIdentifierAsWritten(string sql)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Identifier, sql, sql, 0), token);
    }
}
