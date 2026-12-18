using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The choice after CREATE (sqlite.org <c>lang_createtable.html</c>, <c>lang_createindex.html</c>, SQLite 3.50.4).
/// CREATE VIEW, TRIGGER and VIRTUAL TABLE are outside this library's subset (ADR-0153): each is the syntax error at
/// its keyword. The rest is observed from the pinned sqlite3 3.50.4 shell.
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
    [DataRow("create view v as select 1", "near \"view\": syntax error")]
    [DataRow("create temp view v as select 1", "near \"view\": syntax error")]
    [DataRow("create trigger tr after insert on t begin select 1; end", "near \"trigger\": syntax error")]
    [DataRow("create virtual table v using fts5(a)", "near \"virtual\": syntax error")]
    public void Parse_NotATableOrIndex_IsASyntaxErrorAtTheKeyword(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
