using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// <c>round(X)</c> and <c>round(X,Y)</c>, <c>lang_corefunc.html</c>. Rows marked observed come from the sqlite3 3.50.4 shell, written as it shows <c>typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class RoundFunctionTests
{
    [TestMethod]
    [DataRow("round", "2.5", "real:3.0", DisplayName = "round: observed, a half rounds away from zero")]
    [DataRow("round", "-2.5", "real:-3.0", DisplayName = "round: observed, a negative half rounds away from zero")]
    [DataRow("round", "1.2345; 2", "real:1.23", DisplayName = "round: lang_corefunc, X rounded to Y digits right of the point")]
    [DataRow("round", "5", "real:5.0", DisplayName = "round: lang_corefunc, a floating-point value even for an INTEGER")]
    [DataRow("round", "NULL", "null", DisplayName = "round: observed, NULL X")]
    [DataRow("round", "1.5; NULL", "null", DisplayName = "round: observed, NULL Y")]
    [DataRow("round", "NULL; 1", "null", DisplayName = "round: observed, NULL X with Y")]
    [DataRow("round", "'abc'", "real:0.0", DisplayName = "round: observed, text that is not a number is 0")]
    [DataRow("round", "'2.5x'", "real:3.0", DisplayName = "round: observed, text is read by its numeric prefix")]
    [DataRow("round", "x'332E35'", "real:4.0", DisplayName = "round: observed, a blob is read as its text")]
    [DataRow("round", "1234.5; -1", "real:1235.0", DisplayName = "round: lang_corefunc, a negative Y is taken to be 0")]
    [DataRow("round", "1.25; 1", "real:1.3", DisplayName = "round: observed, an exact half rounds away from zero")]
    [DataRow("round", "-1.25; 1", "real:-1.3", DisplayName = "round: observed, a negative exact half")]
    [DataRow("round", "2.675; 2", "real:2.67", DisplayName = "round: observed, 2.675 is stored a little below the half")]
    [DataRow("round", "99.995; 2", "real:100.0", DisplayName = "round: observed, 99.995 is stored a little above the half")]
    [DataRow("round", "49.995; 2", "real:49.99", DisplayName = "round: observed, 49.995 is stored a little below the half")]
    [DataRow("round", "0.245; 2", "real:0.24", DisplayName = "round: observed, 0.245 is stored a little below the half")]
    [DataRow("round", "0.15; 1", "real:0.1", DisplayName = "round: observed, 0.15 is stored a little below the half")]
    [DataRow("round", "0.45; 1", "real:0.5", DisplayName = "round: observed, 0.45 is stored a little above the half")]
    [DataRow("round", "0.5", "real:1.0", DisplayName = "round: observed, one half")]
    [DataRow("round", "-0.4", "real:0.0", DisplayName = "round: observed, a negative number rounding to zero")]
    [DataRow("round", "3.14159; 3", "real:3.142", DisplayName = "round: observed, three places")]
    [DataRow("round", "-3.14159; 3", "real:-3.142", DisplayName = "round: observed, three places of a negative number")]
    [DataRow("round", "1e20", "real:1.0e+20", DisplayName = "round: observed, a number beyond 64 bits")]
    [DataRow("round", "9223372036854775807", "real:9.22337203685478e+18", DisplayName = "round: observed, the greatest INTEGER is a REAL")]
    [DataRow("round", "1e999", "real:Inf", DisplayName = "round: observed, infinity")]
    [DataRow("round", "-1e999", "real:-Inf", DisplayName = "round: observed, negative infinity")]
    [DataRow("round", "1.5; 40", "real:1.5", DisplayName = "round: observed, more places than the number has")]
    [DataRow("round", "123.456; 1000", "real:123.456", DisplayName = "round: observed, places beyond 30")]
    [DataRow("round", "1.26e-29; 35", "real:1.3e-29", DisplayName = "round: observed, places are held to 30")]
    [DataRow("round", "1.26e-29; 30", "real:1.3e-29", DisplayName = "round: observed, 30 places")]
    [DataRow("round", "1.26e-28; 35", "real:1.26e-28", DisplayName = "round: observed, 30 places keep three digits of 1.26e-28")]
    [DataRow("round", "5e-324; 400", "real:0.0", DisplayName = "round: observed, the least double rounds to 0 at 30 places")]
    [DataRow("round", "1.123456789; '3'", "real:1.123", DisplayName = "round: observed, Y as text")]
    [DataRow("round", "1.123; 'x'", "real:1.0", DisplayName = "round: observed, Y text that is not a number is 0")]
    [DataRow("round", "1.123; 2.9", "real:1.12", DisplayName = "round: observed, a REAL Y is truncated")]
    [DataRow("round", "1.5; 1e20", "real:1.5", DisplayName = "round: observed, a huge REAL Y")]
    [DataRow("round", "1.123456; '1e1'", "real:1.1", DisplayName = "round: observed, Y text is read by its integer prefix")]
    [DataRow("round", "1.123456; ' 3'", "real:1.123", DisplayName = "round: observed, Y text with leading white space")]
    [DataRow("round", "1.123456; x'33'", "real:1.123", DisplayName = "round: observed, Y as a blob")]
    [DataRow("round", "1.123456; -1e20", "real:1.0", DisplayName = "round: observed, a huge negative Y is 0")]
    [DataRow("round", "1.123456; 9223372036854775807", "real:1.123456", DisplayName = "round: observed, the greatest INTEGER Y")]
    [DataRow("round", "1.123456; '99999999999999999999'", "real:1.123456", DisplayName = "round: observed, Y text beyond 64 bits")]
    [DataRow("round", "1.123456; '-99999999999999999999'", "real:1.0", DisplayName = "round: observed, negative Y text beyond 64 bits")]
    [DataRow("round", "999.995; 2", "real:1000.0", DisplayName = "round: observed, 999.995 is stored a little above the half")]
    public void Invoke_Arguments_ReturnsWhatSqliteReturns(string name, string arguments, string expected)
    {
        string result = FunctionCalls.Scalar(name, arguments);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(0.49999999999999994, 0, 1.0, DisplayName = "observed, with no places a half is added, so the double below 0.5 rounds up")]
    [DataRow(4503599627370497.0, 0, 4503599627370497.0, DisplayName = "observed, from 2^52 on a double is returned as it is")]
    [DataRow(4503599627370495.5, 0, 4503599627370496.0, DisplayName = "observed, a half just below 2^52 rounds up")]
    [DataRow(1000000000000000.5, 0, 1000000000000001.0, DisplayName = "observed, a half above 1e15 rounds away from zero")]
    [DataRow(0.12345678901234567, 17, 0.12345678901234566, DisplayName = "observed, 17 places keep the double")]
    [DataRow(0.12345678901234567, 16, 0.1234567890123457, DisplayName = "observed, 16 places")]
    [DataRow(123.45678901234567, 14, 123.45678901234567, DisplayName = "observed, 14 places of a number above 100")]
    [DataRow(1.2345678901234567e-30, 31, 1e-30, DisplayName = "observed, places are held to 30")]
    [DataRow(2.675, 2, 2.67, DisplayName = "observed, 2.675 is stored below the half")]
    [DataRow(-2.675, 2, -2.67, DisplayName = "observed, a negative number rounds as its magnitude")]
    public void Invoke_RealAndPlaces_ReturnsTheExactDoubleSqliteReturns(double value, int places, double expected)
    {
        Assert.IsTrue(SqlFunctionRegistry.BuiltIn.TryFindScalar("round", 2, out IScalarFunction? round));

        SqlValue result = round.Invoke([SqlValue.FromReal(value), SqlValue.FromInteger(places)]);

        Assert.AreEqual(expected, result.Real);
    }
}
