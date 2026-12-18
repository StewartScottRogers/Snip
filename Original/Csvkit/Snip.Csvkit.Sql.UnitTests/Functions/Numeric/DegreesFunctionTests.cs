using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>degrees(X)</c>, <c>lang_mathfunc.html</c>: math functions return NULL for NULL, for text or blobs that are not readily numbers, and for domain errors. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class DegreesFunctionTests
{
    [TestMethod]
    [DataRow("degrees", "3.141592653589793", "real:180.0", DisplayName = "degrees: lang_mathfunc, radians into degrees")]
    [DataRow("degrees", "1", "real:57.2957795130823", DisplayName = "degrees: observed, one radian")]
    [DataRow("degrees", "NULL", "null", DisplayName = "degrees: lang_mathfunc, NULL")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(1.0, 57.295779513082323, DisplayName = "observed, degrees(1)")]
    [DataRow(0.1, 5.729577951308233, DisplayName = "observed, degrees(0.1) is X * (180 / pi), not X * 180 / pi")]
    [DataRow(123.456, 7073.5077555670914, DisplayName = "observed, degrees(123.456)")]
    public void Invoke_Radians_ReturnsTheExactDoubleSqliteReturns(double radians, double expected)
    {
        Assert.IsTrue(SqlFunctionRegistry.BuiltIn.TryFindScalar("degrees", 1, out IScalarFunction? degrees));

        SqlValue result = degrees.Invoke([SqlValue.FromReal(radians)]);

        Assert.AreEqual(expected, result.Real);
    }
}
