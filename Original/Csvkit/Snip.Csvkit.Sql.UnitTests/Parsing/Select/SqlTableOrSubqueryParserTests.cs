using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// FROM sources, from sqlite.org <c>syntax/table-or-subquery.html</c> and <c>lang_select.html</c> sections 2.2 and 8
/// (table-valued functions), SQLite 3.50.4. INDEXED BY is outside the subset (ADR-0153). Rows marked observed were
/// measured with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlTableOrSubqueryParserTests
{
    [TestMethod]
    [DataRow("t", null, "t", null, DisplayName = "Table")]
    [DataRow("main.t", "main", "t", null, DisplayName = "Schema and table")]
    [DataRow("main.t x", "main", "t", "x", DisplayName = "Implicit alias")]
    [DataRow("'t' AS x", null, "t", "x", DisplayName = "String table name (observed)")]
    [DataRow("t NOT INDEXED", null, "t", null, DisplayName = "NOT INDEXED is taken and dropped (observed: runs)")]
    [DataRow("t AS x NOT INDEXED", null, "t", "x", DisplayName = "Alias, then NOT INDEXED (observed)")]
    public void Parse_Table_GivesTheReference(string from, string? schema, string name, string? alias)
    {
        SqlTableSource? source = FromOf("SELECT * FROM " + from);

        Assert.AreEqual(new SqlTableReference(new SqlQualifiedName(schema, name), alias), source);
    }

    [TestMethod]
    public void Parse_TableFunction_KeepsArgumentsAndAlias()
    {
        SqlTableSource? source = FromOf("SELECT * FROM main.json_each('[1]', 2) AS j");

        Assert.AreEqual(new SqlTableFunctionSource(new SqlQualifiedName("main", "json_each"), [Text("[1]"), Integer("2")], "j"), source);
    }

    [TestMethod]
    public void Parse_TableFunctionWithoutArguments_HasNone()
    {
        SqlTableSource? source = FromOf("SELECT * FROM f()");

        Assert.AreEqual(new SqlTableFunctionSource(new SqlQualifiedName(null, "f"), [], null), source, "observed: parses, then no such table: f");
    }

    [TestMethod]
    [DataRow("(SELECT 1) AS s", "s", DisplayName = "With AS")]
    [DataRow("(SELECT 1) s", "s", DisplayName = "Implicit alias")]
    [DataRow("(SELECT 1)", null, DisplayName = "No alias")]
    [DataRow("((SELECT 1))", null, DisplayName = "Parenthesized again (observed)")]
    [DataRow("((SELECT 1) a) s", "s", DisplayName = "The outer alias replaces the inner (observed)")]
    public void Parse_Subquery_GivesTheSubquerySource(string from, string? alias)
    {
        SqlTableSource? source = FromOf("SELECT * FROM " + from);

        Assert.AreEqual(new SqlSubquerySource(Statement(SelectInteger("1")), alias), source);
    }

    [TestMethod]
    [DataRow("(t)", null, DisplayName = "Parenthesized table (observed)")]
    [DataRow("(t) AS x", "x", DisplayName = "Alias outside (observed)")]
    [DataRow("(t q) AS x", "x", DisplayName = "Outer alias replaces the inner (observed: q.a is no such column)")]
    public void Parse_ParenthesizedTable_IsTheTable(string from, string? alias)
    {
        SqlTableSource? source = FromOf("SELECT * FROM " + from);

        Assert.AreEqual(Table("t", alias), source);
    }

    [TestMethod]
    public void Parse_ParenthesizedTableFunctionWithAlias_TakesTheAlias()
    {
        SqlTableSource? source = FromOf("SELECT * FROM (f(1)) x");

        Assert.AreEqual(new SqlTableFunctionSource(new SqlQualifiedName(null, "f"), [Integer("1")], "x"), source);
    }

    [TestMethod]
    public void Parse_ParenthesizedJoin_IsTheJoin()
    {
        SqlTableSource? source = FromOf("SELECT * FROM (t, u) JOIN v");

        Assert.AreEqual(Join(Join(Table("t"), SqlJoinKind.Comma, Table("u")), SqlJoinKind.Inner, Table("v")), source);
    }

    [TestMethod]
    public void Parse_ParenthesizedJoinWithAlias_WrapsItAsASubquery()
    {
        SqlTableSource? source = FromOf("SELECT * FROM (t JOIN u) AS x");

        SqlSelectStatement selectAll = Statement(CoreFrom(Join(Table("t"), SqlJoinKind.Inner, Table("u")), Star()));
        Assert.AreEqual(new SqlSubquerySource(selectAll, "x"), source);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t INDEXED BY i", "near \"INDEXED\": syntax error", DisplayName = "Refused at INDEXED")]
    [DataRow("SELECT * FROM t AS x indexed by i", "near \"indexed\": syntax error", DisplayName = "As written, after an alias")]
    [DataRow("SELECT * FROM t INDEXED", "incomplete input", DisplayName = "INDEXED is never an alias (observed)")]
    [DataRow("SELECT * FROM t INDEXED i", "near \"i\": syntax error", DisplayName = "INDEXED without BY (observed)")]
    [DataRow("SELECT * FROM t INDEXED BY", "incomplete input", DisplayName = "INDEXED BY without a name")]
    public void Parse_IndexedBy_IsRefused(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }

    [TestMethod]
    [DataRow("SELECT * FROM main.", "incomplete input", DisplayName = "Schema without a table (observed)")]
    [DataRow("SELECT * FROM main.t.x", "near \".\": syntax error", DisplayName = "Three-part name (observed)")]
    [DataRow("SELECT * FROM f(", "incomplete input", DisplayName = "Unclosed arguments (observed)")]
    [DataRow("SELECT * FROM (SELECT 1) AS", "incomplete input", DisplayName = "AS without an alias (observed)")]
    [DataRow("SELECT * FROM (SELECT 1", "incomplete input", DisplayName = "Unclosed subquery")]
    [DataRow("SELECT * FROM (t", "incomplete input", DisplayName = "Unclosed parenthesized table")]
    [DataRow("SELECT * FROM 1", "near \"1\": syntax error", DisplayName = "A number (observed)")]
    [DataRow("SELECT * FROM t NOT x", "near \"x\": syntax error", DisplayName = "NOT without INDEXED (observed)")]
    public void Parse_MalformedSource_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
