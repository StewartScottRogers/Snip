using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>radians(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class RadiansFunctionTests
{
    [TestMethod]
    [DataRow("radians", "180", "real:3.14159265358979", DisplayName = "radians: lang_mathfunc, degrees into radians")]
    [DataRow("radians", "NULL", "null", DisplayName = "radians: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(0.1, 0.0017453292519943296, DisplayName = "observed, radians(0.1)")]
    [DataRow(123.456, 2.1547136813421197, DisplayName = "observed, radians(123.456)")]
    public void Invoke_Degrees_ReturnsTheExactDoubleSqliteReturns(double degrees, double expected)
    {
        Assert.IsTrue(SqlFunctionRegistry.BuiltIn.TryFindScalar("radians", 1, out IScalarFunction? radians));

        SqlValue result = radians.Invoke([SqlValue.FromReal(degrees)]);

        Assert.AreEqual(expected, result.Real);
    }
}
