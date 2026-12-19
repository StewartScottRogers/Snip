using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// <c>sum(X)</c>, <c>lang_aggfunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell over <c>WITH t(x) AS (VALUES ...)</c>, written as it
/// shows <c>typeof(x) || ':' || x</c>; rows are stepped in the order given.
/// </summary>
[TestClass]
public sealed class SumFunctionTests
{
    [TestMethod]
    [DataRow("sum", 1, "1 | 2 | 3", "integer:6", DisplayName = "sum: lang_aggfunc, an integer value if all non-NULL inputs are integers")]
    [DataRow("sum", 1, "1 | 2.5 | NULL", "real:3.5", DisplayName = "sum: lang_aggfunc, a floating point value if any input is not an integer")]
    [DataRow("sum", 1, "", "null", DisplayName = "sum: lang_aggfunc, NULL with no non-NULL input rows")]
    [DataRow("sum", 1, "NULL | NULL", "null", DisplayName = "sum: lang_aggfunc, NULL when every input is NULL")]
    [DataRow("sum", 1, "-9223372036854775807 | -1", "integer:-9223372036854775808", DisplayName = "sum: observed, the least integer is no overflow")]
    [DataRow("sum", 1, "9223372036854775807 | 1 | 1.0", "real:9.22337203685478e+18", DisplayName = "sum: lang_aggfunc, no overflow error once an input is a REAL")]
    [DataRow("sum", 1, "1.0 | 9223372036854775807 | 1", "real:9.22337203685478e+18", DisplayName = "sum: lang_aggfunc, no overflow error if any prior input was a REAL")]
    [DataRow("sum", 1, "'3' | '4'", "integer:7", DisplayName = "sum: observed, integer text sums as INTEGER")]
    [DataRow("sum", 1, "' 4 '", "integer:4", DisplayName = "sum: observed, white space around integer text")]
    [DataRow("sum", 1, "'3.0'", "real:3.0", DisplayName = "sum: observed, real text is REAL")]
    [DataRow("sum", 1, "'1e3'", "real:1000.0", DisplayName = "sum: observed, an exponent makes text REAL")]
    [DataRow("sum", 1, "'9223372036854775808'", "real:9.22337203685478e+18", DisplayName = "sum: observed, integer text beyond 64 bits is REAL")]
    [DataRow("sum", 1, "'abc'", "real:0.0", DisplayName = "sum: observed, text that is not a number adds 0.0 and makes the sum REAL")]
    [DataRow("sum", 1, "'5x'", "real:5.0", DisplayName = "sum: observed, text is read by its numeric prefix")]
    [DataRow("sum", 1, "x'34'", "real:4.0", DisplayName = "sum: observed, a blob is read as its text, as a REAL")]
    [DataRow("sum", 1, "x'41'", "real:0.0", DisplayName = "sum: observed, a blob that is not a number")]
    [DataRow("sum", 1, "'3' | 'abc' | '2.5' | x'34' | ' 4 ' | '5x'", "real:18.5", DisplayName = "sum: observed, mixed text and blobs")]
    [DataRow("sum", 1, "1.0 | -1e999 | 2.0 | 1e999 | 3.0", "null", DisplayName = "sum: lang_aggfunc, NULL when infinities of both signs meet")]
    [DataRow("sum", 1, "1e308 | 1e308", "real:Inf", DisplayName = "sum: lang_aggfunc, too large a sum is infinity")]
    [DataRow("sum", 1, "1e308 | 1e308 | -1e308", "real:Inf", DisplayName = "sum: observed, an infinite sum stays infinite")]
    [DataRow("sum", 1, "1e999 | 1 | 2", "real:Inf", DisplayName = "sum: observed, an infinite input")]
    [DataRow("sum", 1, "-0.0 | 0", "real:0.0", DisplayName = "sum: observed, negative zero")]
    public void Start_RowsSteppedInOrder_FinishesWithWhatSqliteReturns(string name, int argumentCount, string rows, string expected)
    {
        string result = AggregateCalls.Aggregate(name, argumentCount, rows);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("9223372036854775807 | 1", DisplayName = "lang_aggfunc, an integer overflow when all inputs are integers")]
    [DataRow("9223372036854775807 | 1 | -5", DisplayName = "lang_aggfunc, an overflow at any point, even if the final sum fits")]
    [DataRow("-9223372036854775807 | -1 | -1", DisplayName = "observed, a negative overflow")]
    [DataRow("9223372036854775807 | NULL | '1'", DisplayName = "observed, integer text and NULL keep the inputs integers")]
    public void Finish_IntegerSumOverflows_ThrowsIntegerOverflow(string rows)
    {
        ISqlAggregateAccumulator sum = AggregateCalls.Find("sum", 1).Start();

        SqlException error = Assert.ThrowsExactly<SqlException>(() => AggregateCalls.Run(sum, rows));

        Assert.AreEqual("integer overflow", error.Message);
    }

    [TestMethod]
    [DataRow("0.1 | 0.2 | 0.3", 0.6, DisplayName = "observed, the sum is compensated: exactly the double 0.6")]
    [DataRow("1.55e+308 | 1.23 | 3.2e-16 | -1.23 | -1.55e308", 2.2204460492503131e-16, DisplayName = "lang_aggfunc, the imprecise sum of the decimal_sum example")]
    [DataRow("1e16 | 1 | 1 | -1e16", 2.0, DisplayName = "observed, small integers are not swamped")]
    [DataRow("9007199254740993 | 1.0", 9007199254740994.0, DisplayName = "observed, an INTEGER is added without losing its low bits")]
    [DataRow("1.0 | 9007199254740993", 9007199254740994.0, DisplayName = "observed, in either order")]
    [DataRow("9223372036854775807 | 9223372036854775807 | 1.5", 1.8446744073709552e+19, DisplayName = "observed, integers beyond 64 bits once a REAL is seen")]
    public void Finish_RealInputs_ReturnsTheExactDoubleSqliteReturns(string rows, double expected)
    {
        ISqlAggregateAccumulator sum = AggregateCalls.Find("sum", 1).Start();

        SqlValue result = AggregateCalls.Run(sum, rows);

        Assert.AreEqual(expected, result.Real);
    }
}
