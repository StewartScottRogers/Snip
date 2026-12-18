using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// LIKE matching: sqlite.org <c>lang_expr.html</c> section 5, SQLite 3.50.4 documentation. Rows marked observed come from
/// the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlLikePatternTests
{
    [TestMethod]
    [DataRow("aBc", "abc", true, DisplayName = "5: case-insensitive for ASCII")]
    [DataRow("abc", "a%", true, DisplayName = "5: % matches any run")]
    [DataRow("abc", "%", true)]
    [DataRow("", "%", true)]
    [DataRow("abc", "%c%", true)]
    [DataRow("abc", "%b", false)]
    [DataRow("abc", "a_c", true, DisplayName = "5: _ matches one character")]
    [DataRow("ac", "a_c", false)]
    [DataRow("Ä", "ä", false, DisplayName = "5: no case folding beyond ASCII")]
    [DataRow("é", "_", true, DisplayName = "_ matches one character, not one UTF-16 unit")]
    [DataRow("😀", "_", true)]
    [DataRow("abcbd", "a%bd", true, DisplayName = "% backtracks")]
    [DataRow("ab", "abc", false)]
    [DataRow("abc", "ab", false)]
    public void IsMatch_NoEscape_MatchesSqlite(string text, string pattern, bool expected)
    {
        bool matched = SqlLikePattern.IsMatch(text, pattern, null);

        Assert.AreEqual(expected, matched);
    }

    [TestMethod]
    [DataRow("a%c", "a\\%c", true, DisplayName = "5: escape then % matches a literal %")]
    [DataRow("abc", "a\\%c", false)]
    [DataRow("a_c", "a\\_c", true)]
    [DataRow("abc", "a\\_c", false)]
    [DataRow("a\\c", "a\\\\c", true, DisplayName = "5: a doubled escape matches the escape")]
    [DataRow("abc", "abc\\", false, DisplayName = "Observed: a trailing escape matches nothing")]
    [DataRow("abcd", "abc\\", false)]
    [DataRow("abcd", "%\\", false)]
    [DataRow("a", "\\A", true, DisplayName = "Observed: an escaped letter still ignores ASCII case")]
    [DataRow("x%", "%\\%", true)]
    public void IsMatch_BackslashEscape_MatchesLiterally(string text, string pattern, bool expected)
    {
        bool matched = SqlLikePattern.IsMatch(text, pattern, '\\');

        Assert.AreEqual(expected, matched);
    }

    [TestMethod]
    public void IsMatch_EscapeIsPercent_EscapesInsteadOfMatchingRuns()
    {
        bool literal = SqlLikePattern.IsMatch("a%", "a%%", '%');
        bool notRun = SqlLikePattern.IsMatch("abc", "a%%", '%');

        Assert.IsTrue(literal);
        Assert.IsFalse(notRun);
    }

    [TestMethod]
    public void IsMatch_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlLikePattern.IsMatch(null!, "a", null));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlLikePattern.IsMatch("a", null!, null));
    }
}
