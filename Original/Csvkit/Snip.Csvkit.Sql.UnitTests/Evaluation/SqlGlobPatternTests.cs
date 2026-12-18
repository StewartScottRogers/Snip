using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// GLOB matching: sqlite.org <c>lang_expr.html</c> section 5 ("the Unix file globbing syntax ... GLOB is case
/// sensitive"), SQLite 3.50.4 documentation. The set rows are observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlGlobPatternTests
{
    [TestMethod]
    [DataRow("abc", "a*", true)]
    [DataRow("abc", "A*", false, DisplayName = "5: case sensitive")]
    [DataRow("abc", "a?c", true)]
    [DataRow("abc", "*c*", true)]
    [DataRow("abc", "*", true)]
    [DataRow("", "*", true)]
    [DataRow("abc", "*b", false)]
    [DataRow("abcbd", "a*bd", true)]
    [DataRow("abc", "[a-c]bc", true, DisplayName = "Observed: a range")]
    [DataRow("dbc", "[^a-c]bc", true, DisplayName = "Observed: ^ negates a set")]
    [DataRow("abc", "[^a-c]bc", false)]
    [DataRow("a]c", "a[]]c", true, DisplayName = "Observed: ] first is a member")]
    [DataRow("a-c", "a[a-]c", true, DisplayName = "Observed: - before ] is a member")]
    [DataRow("abc", "[c-a]bc", false, DisplayName = "Observed: a reversed range matches nothing")]
    [DataRow("a[", "a[", false, DisplayName = "Observed: an unclosed [ matches nothing")]
    [DataRow("ab", "a[b", false)]
    [DataRow("*", "[*]", true)]
    [DataRow("b", "[!a]", false, DisplayName = "Observed: ! does not negate")]
    [DataRow("!", "[!a]", true)]
    [DataRow("a^", "a[]^]", true)]
    [DataRow("x", "[^]]", true)]
    [DataRow("é", "?", true)]
    public void IsMatch_Pattern_MatchesSqlite(string text, string pattern, bool expected)
    {
        bool matched = SqlGlobPattern.IsMatch(text, pattern);

        Assert.AreEqual(expected, matched);
    }

    [TestMethod]
    public void IsMatch_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlGlobPattern.IsMatch(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlGlobPattern.IsMatch("a", null!));
    }
}
