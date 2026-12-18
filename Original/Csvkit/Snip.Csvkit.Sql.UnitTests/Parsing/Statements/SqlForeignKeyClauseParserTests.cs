using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The foreign key clause (sqlite.org <c>syntax/foreign-key-clause.html</c>, SQLite 3.50.4): only the parent table
/// and columns are kept. Rows the page does not settle are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlForeignKeyClauseParserTests
{
    private static SqlColumnConstraint ReferenceOf(string column) => ParseColumn(column).Constraints.Single();

    [TestMethod]
    [DataRow("a REFERENCES u")]
    [DataRow("a REFERENCES 'u'")]
    [DataRow("a REFERENCES u ON DELETE SET NULL ON UPDATE SET DEFAULT")]
    [DataRow("a REFERENCES u ON DELETE CASCADE ON UPDATE RESTRICT ON DELETE NO ACTION")]
    [DataRow("a REFERENCES u MATCH simple MATCH 'full'")]
    [DataRow("a REFERENCES u ON INSERT CASCADE")]
    public void Parse_ActionsAndMatch_ParseAndAreNotKept(string column)
    {
        SqlColumnConstraint constraint = ReferenceOf(column);

        Assert.AreEqual(new SqlReferencesColumnConstraint(null, new SqlForeignKeyReference("u", [])), constraint);
    }

    [TestMethod]
    public void Parse_ParentColumns_AreKept()
    {
        SqlColumnConstraint constraint = ReferenceOf("a REFERENCES u (x, \"y\") ON UPDATE SET NULL MATCH simple");

        Assert.AreEqual(new SqlReferencesColumnConstraint(null, new SqlForeignKeyReference("u", ["x", "y"])), constraint);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(x, a references u(x collate nocase desc))", "syntax error after column name \"x\"")]
    [DataRow("CREATE TABLE t(x, a references u(x collate nocase))", "syntax error after column name \"x\"")]
    [DataRow("CREATE TABLE t(x, a references u(x asc))", "syntax error after column name \"x\"")]
    [DataRow("CREATE TABLE t(x, a references u on delete no)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(x, a references u on)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(x, a references u on \"delete\" cascade)", "near \"\"delete\"\": syntax error")]
    [DataRow("CREATE TABLE t(x, a references u on delete foo)", "near \"foo\": syntax error")]
    [DataRow("CREATE TABLE t(a references u on delete set)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a references u match)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a references u initially deferred)", "near \"initially\": syntax error")]
    [DataRow("CREATE TABLE t(a references u not deferrable initially later)", "near \"later\": syntax error")]
    [DataRow("CREATE TABLE t(a references u(x) not)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a references u (x,))", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a references u ())", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a references u.v)", "near \".\": syntax error")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
