namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>group_concat(X)</c> and <c>group_concat(X,Y)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class GroupConcatFunctionTests
{
    [TestMethod]
    [DataRow("group_concat", 1, "'b' | 'a' | 'c'", "text:b,a,c", DisplayName = "group_concat: lang_aggfunc, a comma is the separator when Y is omitted; the order is the order of input")]
    [DataRow("group_concat", 2, "'b'; '-' | 'a'; '-' | 'c'; '-'", "text:b-a-c", DisplayName = "group_concat: lang_aggfunc, Y is the separator between instances of X")]
    [DataRow("group_concat", 1, "NULL | 'a' | NULL | 'b'", "text:a,b", DisplayName = "group_concat: lang_aggfunc, only non-NULL values of X")]
    [DataRow("group_concat", 1, "", "null", DisplayName = "group_concat: observed, NULL with no rows")]
    [DataRow("group_concat", 1, "NULL | NULL", "null", DisplayName = "group_concat: observed, NULL when every X is NULL")]
    [DataRow("group_concat", 2, "'a'; NULL | 'b'; NULL | 'c'; '3'", "text:ab3c", DisplayName = "group_concat: observed, each value is preceded by its own row's separator; a NULL separator is empty")]
    [DataRow("group_concat", 2, "'a'; '1' | 'b'; '2' | 'c'; '3'", "text:a2b3c", DisplayName = "group_concat: observed, the first row's separator is never used")]
    [DataRow("group_concat", 1, "1 | 2.5 | 1e20 | x'41' | NULL | '' | 'z'", "text:1,2.5,1.0e+20,A,,z", DisplayName = "group_concat: observed, numbers as SQLite writes them, a blob as its text")]
    [DataRow("group_concat", 1, "'' | ''", "text:,", DisplayName = "group_concat: observed, empty strings are values")]
    [DataRow("group_concat", 1, "''", "text:", DisplayName = "group_concat: observed, one empty string is empty text, not NULL")]
    [DataRow("group_concat", 2, "'a'; 5 | 'b'; 5", "text:a5b", DisplayName = "group_concat: observed, an INTEGER separator")]
    [DataRow("group_concat", 2, "'a'; 2.5 | 'b'; 2.5", "text:a2.5b", DisplayName = "group_concat: observed, a REAL separator")]
    [DataRow("group_concat", 2, "'a'; x'2D' | 'b'; x'2D'", "text:a-b", DisplayName = "group_concat: observed, a blob separator")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }
}
