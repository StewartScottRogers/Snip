namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>avg(X)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class AvgFunctionTests
{
    [TestMethod]
    [DataRow("avg", 1, "1 | 2 | 3", "real:2.0", DisplayName = "avg: lang_aggfunc, a floating point value even if all inputs are integers")]
    [DataRow("avg", 1, "1 | 2.5 | NULL", "real:1.75", DisplayName = "avg: lang_aggfunc, the average of the non-NULL values")]
    [DataRow("avg", 1, "", "null", DisplayName = "avg: lang_aggfunc, NULL if there are no non-NULL inputs")]
    [DataRow("avg", 1, "NULL | NULL", "null", DisplayName = "avg: lang_aggfunc, NULL when every input is NULL")]
    [DataRow("avg", 1, "'abc'", "real:0.0", DisplayName = "avg: lang_aggfunc, strings that do not look like numbers are 0")]
    [DataRow("avg", 1, "x''", "real:0.0", DisplayName = "avg: lang_aggfunc, blobs that do not look like numbers are 0")]
    [DataRow("avg", 1, "'3' | 'abc' | '2.5' | x'34' | ' 4 ' | '5x'", "real:3.08333333333333", DisplayName = "avg: observed, mixed text and blobs")]
    [DataRow("avg", 1, "9223372036854775807 | 1", "real:4.61168601842739e+18", DisplayName = "avg: lang_aggfunc, computed as total()/count(), so no overflow")]
    [DataRow("avg", 1, "1e308 | 1e308", "real:Inf", DisplayName = "avg: observed, an infinite total")]
    [DataRow("avg", 1, "1.0 | -1e999 | 2.0 | 1e999 | 3.0", "null", DisplayName = "avg: lang_aggfunc, NULL when infinities of both signs meet")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }
}
