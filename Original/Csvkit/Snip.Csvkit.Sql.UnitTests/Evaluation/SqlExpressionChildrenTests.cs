using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>The direct subexpressions of each node, which the search for an explicit COLLATE walks.</summary>
[TestClass]
public sealed class SqlExpressionChildrenTests
{
    [TestMethod]
    [DataRow("1 + 2", 2)]
    [DataRow("-1", 1)]
    [DataRow("CAST(1 AS TEXT)", 1)]
    [DataRow("1 BETWEEN 2 AND 3", 3)]
    [DataRow("CASE 1 WHEN 2 THEN 3 ELSE 4 END", 4)]
    [DataRow("CASE WHEN 2 THEN 3 END", 2)]
    [DataRow("f(1, 2)", 2)]
    [DataRow("1 IN (2, 3)", 3)]
    [DataRow("1 IN (SELECT 2)", 1)]
    [DataRow("1 IN t", 1)]
    [DataRow("'a' LIKE 'b' ESCAPE 'c'", 3)]
    [DataRow("'a' GLOB 'b'", 2)]
    [DataRow("(1, 2)", 2)]
    [DataRow("1", 0)]
    [DataRow("a", 0)]
    [DataRow("'a' COLLATE NOCASE", 1)]
    [DataRow("(SELECT 1)", 0)]
    public void Of_Node_ListsItsSubexpressions(string sql, int expected)
    {
        SqlExpression tree = ExpressionTrees.Parse(sql);

        int count = SqlExpressionChildren.Of(tree).Count();

        Assert.AreEqual(expected, count);
    }
}
