using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Lexing;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// The keywords that can stand as names (sqlite.org <c>quirks.html</c> section 9). Observed from the pinned sqlite3
/// 3.50.4 shell by trying each of the 147 keywords of <c>lang_keywords.html</c> as <c>t.keyword</c>: 89 were taken as a
/// column name.
/// </summary>
[TestClass]
public sealed class SqlNameKeywordsTests
{
    [TestMethod]
    public void Count_Always_IsTheEightyNineObserved()
    {
        Assert.AreEqual(89, SqlNameKeywords.Count);
    }

    [TestMethod]
    [DataRow("key")]
    [DataRow("REPLACE")]
    [DataRow("cast")]
    [DataRow("Without")]
    public void IsName_KeywordSQLiteTakesAsAName_IsTrue(string sql)
    {
        SqlToken token = new SqlLexer(sql).Next();

        Assert.IsTrue(SqlNameKeywords.IsName(token));
    }

    [TestMethod]
    [DataRow("select")]
    [DataRow("NULL")]
    [DataRow("case")]
    [DataRow("'text'")]
    [DataRow("1")]
    public void IsName_AnythingElseButAnIdentifier_IsFalse(string sql)
    {
        SqlToken token = new SqlLexer(sql).Next();

        Assert.IsFalse(SqlNameKeywords.IsName(token));
    }

    [TestMethod]
    public void IsName_Identifier_IsTrue()
    {
        Assert.IsTrue(SqlNameKeywords.IsName(new SqlToken(SqlTokenKind.Identifier, "a", "a", 0)));
    }

    [TestMethod]
    public void IsName_NoToken_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlNameKeywords.IsName(null!));
    }
}
