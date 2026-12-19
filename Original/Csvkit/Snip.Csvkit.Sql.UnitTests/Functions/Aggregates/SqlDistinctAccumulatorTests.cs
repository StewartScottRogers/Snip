using Snip.Csvkit.Sql.Functions.Aggregates;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// An aggregate called with DISTINCT, <c>lang_aggfunc.html</c> section 1: duplicate elements are filtered before they
/// reach the aggregate. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlDistinctAccumulatorTests
{
    private const string MixedOnes = "1 | 1.0 | '1' | x'31' | NULL | 2 | 2";

    [TestMethod]
    [DataRow("count", MixedOnes, "integer:4", DisplayName = "count: lang_aggfunc, count(DISTINCT X) counts distinct values; 1 and 1.0 are one (observed)")]
    [DataRow("sum", MixedOnes, "real:5.0", DisplayName = "sum: observed, 1 + '1' + x'31' + 2")]
    [DataRow("group_concat", MixedOnes, "text:1,1,1,2", DisplayName = "group_concat: observed, TEXT and BLOB ones are distinct from the INTEGER")]
    [DataRow("sum", "1.0 | 1", "real:1.0", DisplayName = "sum: observed, the first of equal values is the one kept")]
    [DataRow("group_concat", "1.0 | 1", "text:1.0", DisplayName = "group_concat: observed, the first of equal values is the one kept")]
    [DataRow("avg", "1 | 2 | 2 | 4", "real:2.33333333333333", DisplayName = "avg: observed, avg(DISTINCT x)")]
    [DataRow("total", "1 | 2 | 2 | 4", "real:7.0", DisplayName = "total: observed, total(DISTINCT x)")]
    [DataRow("count", "-0.0 | 0", "integer:1", DisplayName = "count: observed, negative zero and zero are one value")]
    [DataRow("count", "'A' | 'a' | 'B'", "integer:3", DisplayName = "count: observed, BINARY tells A from a")]
    public void Step_DuplicateArguments_ReachTheAggregateOnce(string name, string rows, string expected)
    {
        SqlDistinctAccumulator distinct = new(AggregateCalls.Find(name, 1).Start(), SqlCollations.Binary);

        SqlValue result = AggregateCalls.Run(distinct, rows);

        Assert.AreEqual(expected, StoredValues.Describe(result));
    }

    [TestMethod]
    public void Step_UnderNoCase_TreatsCaseVariantsAsOneValue()
    {
        SqlDistinctAccumulator distinct = new(AggregateCalls.Find("group_concat", 1).Start(), SqlCollations.NoCase);

        SqlValue result = AggregateCalls.Run(distinct, "'A' | 'a' | 'B'");

        Assert.AreEqual("text:A,B", StoredValues.Describe(result), "Observed: group_concat(DISTINCT x COLLATE NOCASE) is A,B.");
    }

    [TestMethod]
    public void Constructor_NullAggregate_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlDistinctAccumulator(null!, SqlCollations.Binary));
    }

    [TestMethod]
    public void Step_NullArguments_Throws()
    {
        SqlDistinctAccumulator distinct = new(AggregateCalls.Find("count", 1).Start(), SqlCollations.Binary);

        Assert.ThrowsExactly<ArgumentNullException>(() => distinct.Step(null!));
    }
}
