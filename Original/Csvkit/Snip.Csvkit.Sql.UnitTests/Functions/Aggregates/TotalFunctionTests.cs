namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>total(X)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class TotalFunctionTests
{
    [TestMethod]
    [DataRow("total", 1, "1 | 2 | 3", "real:6.0", DisplayName = "total: lang_aggfunc, always a floating point value")]
    [DataRow("total", 1, "", "real:0.0", DisplayName = "total: lang_aggfunc, 0.0 with no non-NULL input rows")]
    [DataRow("total", 1, "NULL | NULL", "real:0.0", DisplayName = "total: lang_aggfunc, 0.0 when every input is NULL")]
    [DataRow("total", 1, "9223372036854775807 | 1", "real:9.22337203685478e+18", DisplayName = "total: lang_aggfunc, total never throws an integer overflow")]
    [DataRow("total", 1, "'abc'", "real:0.0", DisplayName = "total: observed, text that is not a number adds 0.0")]
    [DataRow("total", 1, "1.0 | -1e999 | 2.0 | 1e999 | 3.0", "null", DisplayName = "total: lang_aggfunc, NULL when infinities of both signs meet")]
    [DataRow("total", 1, "1e308 | 1e308", "real:Inf", DisplayName = "total: observed, too large a total is infinity")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }
}
