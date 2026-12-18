using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

/// <summary>
/// The right side of IN (sqlite.org <c>lang_expr.html</c> section 8, SQLite 3.50.4): a list in parentheses, which may
/// be empty; a SELECT in parentheses; or a table or table-valued function's name. Error rows are observed from a
/// sqlite3 3.50.4 shell (<c>SELECT 1 IN (1,)</c>).
/// </summary>
[TestClass]
public sealed class SqlInParserTests
{
    [TestMethod]
    public void Parse_List_KeepsEachValue()
    {
        SqlExpression tree = Parse("a IN (1, 'b', c + 1)");

        Assert.AreEqual(new SqlInListExpression(Column("a"), false, [Integer("1"), Text("b"), Binary(SqlBinaryOperator.Add, Column("c"), Integer("1"))]), tree);
    }

    /// <summary>Observed: <c>SELECT 1 IN ()</c> is 0.</summary>
    [TestMethod]
    public void Parse_EmptyList_IsAccepted()
    {
        SqlExpression tree = Parse("a IN ()");

        Assert.AreEqual(new SqlInListExpression(Column("a"), false, []), tree);
    }

    [TestMethod]
    [DataRow("a IN (SELECT 1)", "SELECT")]
    [DataRow("a IN (VALUES 1)", "VALUES")]
    [DataRow("a IN (WITH 1)", "WITH")]
    public void Parse_Subquery_IsGivenToTheSelectParser(string sql, string firstKeyword)
    {
        SqlExpression tree = Parse(sql);

        Assert.AreEqual(new SqlInSelectExpression(Column("a"), false, ExpressionTrees.Select(Integer("1"), "1")), tree, firstKeyword);
    }

    [TestMethod]
    public void Parse_NotInSubquery_IsNegated()
    {
        SqlExpression tree = Parse("a NOT IN (SELECT b)");

        Assert.AreEqual(new SqlInSelectExpression(Column("a"), true, ExpressionTrees.Select(Column("b"), "b")), tree);
    }

    [TestMethod]
    public void Parse_TableName_IsAnInTable()
    {
        SqlExpression tree = Parse("a IN t");

        Assert.AreEqual(new SqlInTableExpression(Column("a"), false, new SqlQualifiedName(null, "t"), null), tree);
    }

    [TestMethod]
    public void Parse_SchemaQualifiedTableName_KeepsTheSchema()
    {
        SqlExpression tree = Parse("a NOT IN main.t");

        Assert.AreEqual(new SqlInTableExpression(Column("a"), true, new SqlQualifiedName("main", "t"), null), tree);
    }

    [TestMethod]
    public void Parse_TableValuedFunction_KeepsItsArguments()
    {
        SqlExpression tree = Parse("a IN json_each('[1]')");

        Assert.AreEqual(new SqlInTableExpression(Column("a"), false, new SqlQualifiedName(null, "json_each"), [Text("[1]")]), tree);
    }

    [TestMethod]
    public void Parse_TableValuedFunctionWithNoArguments_HasAnEmptyList()
    {
        SqlExpression tree = Parse("a IN f()");

        Assert.AreEqual(new SqlInTableExpression(Column("a"), false, new SqlQualifiedName(null, "f"), []), tree);
    }

    [TestMethod]
    [DataRow("a IN (1,)", "near \")\": syntax error")]
    [DataRow("a IN (1 2)", "near \"2\": syntax error")]
    [DataRow("a IN 1", "near \"1\": syntax error")]
    [DataRow("a IN (SELECT 1 2)", "near \"2\": syntax error")]
    public void Parse_MalformedIn_IsSQLitesSyntaxError(string sql, string message)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
