using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The choice after CREATE (sqlite.org <c>lang_createtable.html</c>, <c>lang_createindex.html</c>, SQLite 3.50.4).
/// VIRTUAL TABLE is outside this library's subset (ADR-0153): it is the syntax error at its keyword. The rest is observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateParserTests
{
    [TestMethod]
    [DataRow("create;", "near \";\": syntax error")]
    [DataRow("create", "incomplete input")]
    [DataRow("create foo", "near \"foo\": syntax error")]
    [DataRow("create unique table x(a)", "near \"table\": syntax error")]
    [DataRow("create temp index i on t(a)", "near \"index\": syntax error")]
    [DataRow("create virtual table v using fts5(a)", "near \"virtual\": syntax error")]
    public void Parse_NoObjectOfTheSubset_IsASyntaxErrorAtTheKeyword(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
