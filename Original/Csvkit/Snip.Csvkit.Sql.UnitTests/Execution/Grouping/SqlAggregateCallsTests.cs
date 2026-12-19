using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.UnitTests.Functions.Registry;
using static Snip.Csvkit.Sql.UnitTests.Execution.Grouping.GroupingQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Grouping;

/// <summary>
/// Which calls make a query aggregate: sqlite.org <c>lang_expr.html</c> section 15, SQLite 3.50.4 documentation (a
/// function taking exactly the call's argument count wins over one taking any count, whichever kind it is), over
/// functions registered for the test: <c>f</c> scalar of any count and aggregate of one, <c>h</c> scalar and aggregate
/// of one, <c>k</c> scalar and aggregate of any count. The fake scalar returns its argument count, the fake aggregate
/// its row count.
/// </summary>
[TestClass]
public sealed class SqlAggregateCallsTests
{
    [TestMethod]
    [DataRow("SELECT f(a) FROM t", "'f(a)'\n6", DisplayName = "An aggregate of exactly that count beats a scalar of any")]
    [DataRow("SELECT h(a) FROM t LIMIT 2", "'h(a)'\n1\n1", DisplayName = "Of two taking exactly that count, the scalar")]
    [DataRow("SELECT k(a) FROM t LIMIT 2", "'k(a)'\n1\n1", DisplayName = "Of two taking any count, the scalar")]
    public void Group_CallOfAFunctionOfBothKinds_IsTheOneSqliteChooses(string sql, string expected)
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new FakeScalarFunction("f", SqlFunctionRegistry.AnyArgumentCount));
        functions.Add(new FakeAggregateFunction("f", 1));
        functions.Add(new FakeScalarFunction("h", 1));
        functions.Add(new FakeAggregateFunction("h", 1));
        functions.Add(new FakeScalarFunction("k", SqlFunctionRegistry.AnyArgumentCount));
        functions.Add(new FakeAggregateFunction("k", SqlFunctionRegistry.AnyArgumentCount));
        SqlSelectEnvironment environment = Environment() with { Functions = functions };

        string result = Show(sql, environment);

        Assert.AreEqual(expected, result);
    }
}
