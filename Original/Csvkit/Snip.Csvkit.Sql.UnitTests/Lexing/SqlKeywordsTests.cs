using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>SQLite's keywords, from <c>lang_keywords.html</c> of the SQLite 3.50.4 documentation.</summary>
[TestClass]
public sealed class SqlKeywordsTests
{
    [TestMethod]
    public void Count_TheDocumentedList_Is147()
    {
        int count = SqlKeywords.Count;

        Assert.AreEqual(147, count, "lang_keywords.html: \"the following 147-element list\".");
    }

    [TestMethod]
    [DataRow("ABORT", DisplayName = "The first keyword on the list")]
    [DataRow("WITHOUT", DisplayName = "The last keyword on the list")]
    [DataRow("current_timestamp", DisplayName = "Lower case matches")]
    [DataRow("ReTuRnInG", DisplayName = "Mixed case matches")]
    public void IsKeyword_AListedName_IsTrue(string name)
    {
        bool isKeyword = SqlKeywords.IsKeyword(name);

        Assert.IsTrue(isKeyword);
    }

    [TestMethod]
    [DataRow("selectx", DisplayName = "A longer name is not a keyword")]
    [DataRow("STRICT", DisplayName = "STRICT is not on the 147-element list")]
    [DataRow("\u0131nsert", DisplayName = "A dotless i does not fold to I: only ASCII letters fold")]
    [DataRow("\u017Felect", DisplayName = "A long s does not fold to S")]
    public void IsKeyword_AnUnlistedName_IsFalse(string name)
    {
        bool isKeyword = SqlKeywords.IsKeyword(name);

        Assert.IsFalse(isKeyword);
    }
}
