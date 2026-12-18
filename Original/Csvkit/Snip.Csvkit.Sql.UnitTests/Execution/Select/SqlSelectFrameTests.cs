using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// A row as an expression sees it: <see cref="SqlSelectFrame"/>'s side of <c>ISqlEvaluationScope</c>, which the SQL rows
/// of the other test classes reach through the executor.
/// </summary>
[TestClass]
public sealed class SqlSelectFrameTests
{
    private static readonly SqlFunctionCallExpression CountStar = new("count", false, true, [], [], null);

    [TestMethod]
    public void ResolveAggregate_OutsideAGroup_IsMisuse()
    {
        SqlSelectFrame frame = EmptyFrame();

        string message = Assert.ThrowsExactly<SqlException>(() => frame.ResolveAggregate(CountStar)).Message;

        Assert.AreEqual("misuse of aggregate function count()", message, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    public void WithAggregates_Resolver_AnswersAggregates()
    {
        SqlSelectFrame frame = EmptyFrame().WithAggregates(_ => SqlValue.FromInteger(7));

        SqlValue value = frame.ResolveAggregate(CountStar);

        Assert.AreEqual(7, value.Integer);
    }

    [TestMethod]
    public void StatementTime_IsTheEnvironments()
    {
        SqlSelectFrame frame = EmptyFrame();

        DateTimeOffset time = frame.StatementTime;

        Assert.AreEqual(Environment().StatementTime, time);
    }

    [TestMethod]
    public void TryResolveColumn_NoSourceAndNoOuter_IsFalse()
    {
        SqlSelectFrame frame = EmptyFrame();

        bool found = frame.TryResolveColumn(new SqlColumnExpression(null, null, "a", false), out _);

        Assert.IsFalse(found);
    }

    [TestMethod]
    public void Members_NullArgument_Throw()
    {
        SqlSelectFrame frame = EmptyFrame();

        Assert.ThrowsExactly<ArgumentNullException>(() => frame.WithAggregates(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => frame.TryResolveColumn(null!, out _));
        Assert.ThrowsExactly<ArgumentNullException>(() => frame.BindParameter(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => frame.ReadTable(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => frame.ResolveAggregate(null!));
    }

    private static SqlSelectFrame EmptyFrame() => new(new SqlFrameContext(new SqlSelectExecutor(Environment()), SqlRelation.Empty, null), []);
}
