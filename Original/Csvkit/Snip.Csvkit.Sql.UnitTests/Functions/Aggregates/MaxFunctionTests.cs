using Snip.Csvkit.Sql.Functions.Aggregates;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// The aggregate <c>max(X)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class MaxFunctionTests
{
    [TestMethod]
    [DataRow("max", 1, "3 | 1 | NULL | 2", "integer:3", DisplayName = "max: lang_aggfunc, the maximum value")]
    [DataRow("max", 1, "3 | 'a' | 2.5 | x'00' | NULL", "blob:X'00'", DisplayName = "max: lang_aggfunc, the value an ORDER BY would return last")]
    [DataRow("max", 1, "", "null", DisplayName = "max: lang_aggfunc, NULL with no rows")]
    [DataRow("max", 1, "NULL | NULL", "null", DisplayName = "max: lang_aggfunc, NULL if and only if there are no non-NULL values")]
    [DataRow("max", 1, "0.5 | 1", "integer:1", DisplayName = "max: observed, an INTEGER above a REAL")]
    [DataRow("max", 1, "1 | 1.0", "integer:1", DisplayName = "max: observed, of equal values the first is kept")]
    [DataRow("max", 1, "1.0 | 1", "real:1.0", DisplayName = "max: observed, of equal values the first is kept, in either order")]
    [DataRow("max", 1, "x'01' | x'0100' | 'zz'", "blob:X'0100'", DisplayName = "max: observed, BLOBs compare as memcmp then length")]
    [DataRow("max", 1, "'b' | 'a' | 'B'", "text:b", DisplayName = "max: observed, BINARY puts lower case last")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("max", "'A' | 'a' | 'B'", "text:B", DisplayName = "max: observed, max(x COLLATE NOCASE) is B")]
    [DataRow("max", "'a' | 'B'", "text:B", DisplayName = "max: observed, NOCASE puts B after a")]
    public void StartWithCollation_TextValues_ComparesUnderTheCollation(string name, string rows, string expected)
    {
        ICollatingAggregateFunction function = (ICollatingAggregateFunction)AggregateCalls.Find(name, 1);

        SqlValue result = AggregateCalls.Run(function.Start(SqlCollations.NoCase), rows);

        Assert.AreEqual(expected, StoredValues.Describe(result));
    }
}
