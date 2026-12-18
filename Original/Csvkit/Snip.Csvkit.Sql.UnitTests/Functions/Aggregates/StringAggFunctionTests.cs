namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>string_agg(X,Y)</c>, <c>lang_aggfunc.html</c>: an alias for <c>group_concat(X,Y)</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class StringAggFunctionTests
{
    [TestMethod]
    [DataRow("string_agg", 2, "'b'; '' | 'a'; '' | 'c'; ''", "text:bac", DisplayName = "string_agg: observed, an empty separator")]
    [DataRow("string_agg", 2, "'a'; ';' | 'b'; ';' | 'c'; ';'", "text:a;b;c", DisplayName = "string_agg: lang_aggfunc, Y is the separator")]
    [DataRow("string_agg", 2, "NULL; ','", "null", DisplayName = "string_agg: observed, NULL when every X is NULL")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }
}
