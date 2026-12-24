using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Column constraints written as SQL. The syntax is <c>lang_createtable.html</c>'s; the sqlite3 3.50.4 shell takes tables
/// holding every row here and keeps their text unchanged.
/// </summary>
[TestClass]
public sealed class SqlColumnConstraintTextTests
{
    [TestMethod]
    [DataRow("PRIMARY KEY")]
    [DataRow("PRIMARY KEY DESC ON CONFLICT REPLACE")]
    [DataRow("PRIMARY KEY ON CONFLICT ROLLBACK AUTOINCREMENT")]
    [DataRow("NOT NULL")]
    [DataRow("NOT NULL ON CONFLICT IGNORE")]
    [DataRow("UNIQUE")]
    [DataRow("UNIQUE ON CONFLICT FAIL")]
    [DataRow("CHECK (a  >  1)")]
    [DataRow("DEFAULT 1.5e3")]
    [DataRow("DEFAULT -5")]
    [DataRow("DEFAULT +0x1F")]
    [DataRow("DEFAULT 'it''s'")]
    [DataRow("DEFAULT x'0A1b'")]
    [DataRow("DEFAULT NULL")]
    [DataRow("DEFAULT CURRENT_TIMESTAMP")]
    [DataRow("COLLATE NOCASE")]
    [DataRow("REFERENCES u")]
    [DataRow("REFERENCES \"u v\"(\"y z\")")]
    [DataRow("CONSTRAINT \"my name\" NOT NULL")]
    public void Of_ParsedConstraint_IsItsText(string constraint)
    {
        SqlColumnConstraint parsed = ParseColumn($"a INTEGER {constraint}").Constraints.Single();

        string text = SqlColumnConstraintText.Of(parsed);

        Assert.AreEqual(constraint, text);
    }

    [TestMethod]
    [DataRow("DEFAULT (1 + 2)", "a DEFAULT expression without its CREATE TABLE text is not supported yet")]
    [DataRow("DEFAULT (NOT 1)", "a DEFAULT expression without its CREATE TABLE text is not supported yet")]
    [DataRow("AS (1)", "a generated column without its CREATE TABLE text is not supported yet")]
    public void Of_ConstraintOutsideTheSubset_IsRefused(string constraint, string expected)
    {
        SqlColumnConstraint parsed = ParseColumn($"a INTEGER {constraint}").Constraints.Single();

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqlColumnConstraintText.Of(parsed));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    [DataRow(SqlUnaryOperator.Negate)]
    [DataRow(SqlUnaryOperator.Positive)]
    public void Of_SignedExpression_IsRefused(SqlUnaryOperator sign)
    {
        SqlUnaryExpression value = new(sign, new SqlUnaryExpression(sign, new SqlLiteralExpression(SqlLiteralKind.Integer, "1")));

        Assert.ThrowsExactly<SqlException>(() => SqlColumnConstraintText.Of(new SqlDefaultColumnConstraint(null, value)));
    }
}
