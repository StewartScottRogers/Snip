using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// Choosing a comparison's collation: sqlite.org <c>datatype3.html</c> section 7.1, SQLite 3.50.4 documentation: "If two
/// or more COLLATE operator subexpressions appear anywhere in a comparison, the left most explicit collating function is
/// used regardless of how deeply the COLLATE operators are nested".
/// </summary>
[TestClass]
public sealed class SqlComparisonCollationTests
{
    [TestMethod]
    [DataRow("1", null)]
    [DataRow("'a' COLLATE nocase", "nocase")]
    [DataRow("('a' COLLATE rtrim) || ('b' COLLATE nocase)", "rtrim")]
    [DataRow("1 + (2 * ('a' COLLATE nocase))", "nocase")]
    [DataRow("CASE WHEN 1 THEN 'a' ELSE 'b' COLLATE nocase END", "nocase", DisplayName = "Found even in a branch not taken")]
    [DataRow("f(1, 'a' COLLATE rtrim)", "rtrim")]
    public void ExplicitName_Expression_IsTheLeftmostCollate(string sql, string? expected)
    {
        string? name = SqlComparisonCollation.ExplicitName(ExpressionTrees.Parse(sql));

        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Choose_NoExplicitAndNoColumn_IsBinary()
    {
        SqlOperand left = SqlOperand.Plain(null, SqlValue.FromText("a"));

        SqlCollation collation = SqlComparisonCollation.Choose(left, left);

        Assert.AreSame(SqlCollations.Binary, collation);
    }

    [TestMethod]
    public void Choose_RightColumnOnly_IsTheRightColumnsCollation()
    {
        SqlOperand left = SqlOperand.Plain(null, SqlValue.FromText("a"));
        SqlOperand right = new(null, SqlValue.FromText("A"), SqlAffinity.Text, SqlCollations.Rtrim);

        SqlCollation collation = SqlComparisonCollation.Choose(left, right);

        Assert.AreSame(SqlCollations.Rtrim, collation);
    }
}
