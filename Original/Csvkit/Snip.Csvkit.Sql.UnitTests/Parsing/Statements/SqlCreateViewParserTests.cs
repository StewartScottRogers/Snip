using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Select;
using Snip.Csvkit.Sql.Parsing.Statements;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// CREATE VIEW (sqlite.org <c>lang_createview.html</c>, SQLite 3.50.4), over the real SELECT parser. Error rows are observed
/// from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateViewParserTests
{
    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT 1", false, false, null, "")]
    [DataRow("CREATE TEMP VIEW IF NOT EXISTS temp.v('a', \"b\", key) AS SELECT 1, 2, 3", true, true, "temp", "a,b,key")]
    [DataRow("CREATE TEMPORARY VIEW main.v(x) AS VALUES(1)", true, false, "main", "x")]
    public void Parse_CreateView_KeepsEachPart(string sql, bool isTemporary, bool ifNotExists, string? schema, string columns)
    {
        SqlCreateViewStatement view = (SqlCreateViewStatement)SqlStatementParser.Parse(sql, new SqlSelectParser()).Single();

        Assert.AreEqual((isTemporary, ifNotExists, schema, "v"), (view.IsTemporary, view.IfNotExists, view.View.Schema, view.View.Name));
        Assert.AreEqual(columns, string.Join(',', view.Columns));
    }

    [TestMethod]
    [DataRow("create view v", "incomplete input")]
    [DataRow("create view v as;", "near \";\": syntax error")]
    [DataRow("create view v() as select 1", "near \")\": syntax error")]
    [DataRow("create view v(a int) as select 1", "near \"int\": syntax error")]
    [DataRow("create view v(1) as select 1", "near \"1\": syntax error")]
    [DataRow("create view v(a) select 1", "near \"select\": syntax error")]
    [DataRow("create view v as insert into t values(1)", "near \"insert\": syntax error")]
    [DataRow("create view v as (select 1)", "near \"(\": syntax error")]
    [DataRow("create unique view v as select 1", "near \"view\": syntax error")]
    [DataRow("create view v(a desc) as select ?", "syntax error after column name \"a\"")]
    [DataRow("create view v(b, a collate zz desc) as selec 1,2", "syntax error after column name \"a\"")]
    [DataRow("create view v as select ?", "parameters are not allowed in views")]
    [DataRow("create view x.v as select 1 where :a", "parameters are not allowed in views")]
    [DataRow("create view v as select 1 limit ?", "parameters are not allowed in views")]
    [DataRow("create view v as with q as (select ?) select 1", "parameters are not allowed in views")]
    public void Parse_MalformedView_IsSqliteError(string sql, string expected)
    {
        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqlStatementParser.Parse(sql, new SqlSelectParser()));

        Assert.AreEqual(expected, error.Message);
    }
}
