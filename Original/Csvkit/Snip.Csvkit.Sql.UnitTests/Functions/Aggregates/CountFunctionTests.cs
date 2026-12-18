namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>count(X)</c> and <c>count(*)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class CountFunctionTests
{
    [TestMethod]
    [DataRow("count", 0, "* | * | * | *", "integer:4", DisplayName = "count: lang_aggfunc, count(*) is the number of rows in the group")]
    [DataRow("count", 1, "1 | NULL | 2 | NULL", "integer:2", DisplayName = "count: lang_aggfunc, count(X) counts the times X is not NULL")]
    [DataRow("count", 0, "", "integer:0", DisplayName = "count: observed, count(*) of no rows is 0")]
    [DataRow("count", 1, "", "integer:0", DisplayName = "count: observed, count(X) of no rows is 0")]
    [DataRow("count", 1, "NULL | NULL", "integer:0", DisplayName = "count: observed, count(X) of only NULLs is 0")]
    [DataRow("count", 1, "'' | x'' | 0", "integer:3", DisplayName = "count: observed, empty text, an empty blob and 0 are not NULL")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }
}
