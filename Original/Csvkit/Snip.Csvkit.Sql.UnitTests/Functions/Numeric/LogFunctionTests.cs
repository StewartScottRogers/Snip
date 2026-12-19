using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>log(X)</c> and <c>log(B,X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class LogFunctionTests
{
    [TestMethod]
    [DataRow("log", "100", "real:2.0", DisplayName = "log: lang_mathfunc, log(X) is the base-10 logarithm")]
    [DataRow("log", "0", "null", DisplayName = "log: observed, NULL at 0")]
    [DataRow("log", "-1", "null", DisplayName = "log: observed, NULL below 0")]
    [DataRow("log", "NULL", "null", DisplayName = "log: lang_mathfunc, NULL")]
    [DataRow("log", "2; 8", "real:3.0", DisplayName = "log: lang_mathfunc, log(B,X) takes the base first")]
    [DataRow("log", "8; 2", "real:0.333333333333333", DisplayName = "log: lang_mathfunc, the base is the first argument")]
    [DataRow("log", "1; 8", "null", DisplayName = "log: observed, NULL for base 1")]
    [DataRow("log", "0.5; 8", "null", DisplayName = "log: observed, NULL for a base below 1")]
    [DataRow("log", "0; 8", "null", DisplayName = "log: observed, NULL for base 0")]
    [DataRow("log", "-2; 8", "null", DisplayName = "log: observed, NULL for a negative base")]
    [DataRow("log", "2; 0", "null", DisplayName = "log: observed, NULL for X at 0")]
    [DataRow("log", "2; -1", "null", DisplayName = "log: observed, NULL for X below 0")]
    [DataRow("log", "2; 1", "real:0.0", DisplayName = "log: observed, log of 1")]
    [DataRow("log", "1e999; 8", "real:0.0", DisplayName = "log: observed, an infinite base")]
    [DataRow("log", "2; 1e999", "real:Inf", DisplayName = "log: observed, an infinite X")]
    [DataRow("log", "NULL; 2", "null", DisplayName = "log: lang_mathfunc, NULL base")]
    [DataRow("log", "2; NULL", "null", DisplayName = "log: lang_mathfunc, NULL X")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(10.0, 1000.0, 2.9999999999999996, DisplayName = "observed, log(10,1000) is ln(1000)/ln(10)")]
    [DataRow(3.0, 10.0, 2.0959032742893848, DisplayName = "observed, log(3,10)")]
    public void Invoke_BaseAndOperand_ReturnsTheExactDoubleSqliteReturns(double logBase, double operand, double expected)
    {
        Assert.IsTrue(SqlFunctionRegistry.BuiltIn.TryFindScalar("log", 2, out IScalarFunction? log));

        SqlValue result = log.Invoke([SqlValue.FromReal(logBase), SqlValue.FromReal(operand)]);

        Assert.AreEqual(expected, result.Real);
    }
}
