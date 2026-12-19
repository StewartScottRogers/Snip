using Snip.Csvkit.Sql.Functions.Aggregates;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// The aggregate <c>min(X)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class MinFunctionTests
{
    [TestMethod]
    [DataRow("min", 1, "3 | 1 | NULL | 2", "integer:1", DisplayName = "min: lang_aggfunc, the minimum non-NULL value")]
    [DataRow("min", 1, "3 | 'a' | 2.5 | x'00' | NULL", "real:2.5", DisplayName = "min: lang_aggfunc, the first value an ORDER BY would return, NULL aside")]
    [DataRow("min", 1, "", "null", DisplayName = "min: lang_aggfunc, NULL with no rows")]
    [DataRow("min", 1, "NULL | NULL", "null", DisplayName = "min: lang_aggfunc, NULL if and only if there are no non-NULL values")]
    [DataRow("min", 1, "0.5 | 1", "real:0.5", DisplayName = "min: observed, a REAL below an INTEGER")]
    [DataRow("min", 1, "1 | 1.0", "integer:1", DisplayName = "min: observed, of equal values the first is kept")]
    [DataRow("min", 1, "1.0 | 1", "real:1.0", DisplayName = "min: observed, of equal values the first is kept, in either order")]
    [DataRow("min", 1, "x'01' | x'0100' | 'zz'", "text:zz", DisplayName = "min: observed, TEXT sorts before BLOB")]
    [DataRow("min", 1, "'b' | 'a' | 'B'", "text:B", DisplayName = "min: observed, BINARY puts upper case first")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("min", "'A' | 'a' | 'B'", "text:A", DisplayName = "min: observed, NOCASE keeps the first of A and a")]
    [DataRow("min", "'b' | 'A'", "text:A", DisplayName = "min: observed, NOCASE puts A before b")]
    public void StartWithCollation_TextValues_ComparesUnderTheCollation(string name, string rows, string expected)
    {
        ICollatingAggregateFunction function = (ICollatingAggregateFunction)AggregateCalls.Find(name, 1);

        SqlValue result = AggregateCalls.Run(function.Start(SqlCollations.NoCase), rows);

        Assert.AreEqual(expected, StoredValues.Describe(result));
    }
}
