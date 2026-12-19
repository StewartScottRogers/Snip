using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.UnitTests.Formatting;

/// <summary><c>PyOS_double_to_string</c> pinned from CPython 3.14's <c>Python/pystrtod.c</c> (<c>format_float_short</c>).</summary>
[TestClass]
public sealed class PythonFloatFormatTests
{
    [TestMethod]
    [DataRow(0.125, 'f', 2, false, "0.12", DisplayName = "f: an exact tie rounds half to even")]
    [DataRow(3.5, 'f', 0, false, "4", DisplayName = "f with no places")]
    [DataRow(2.5, 'f', 0, true, "2.", DisplayName = "f with # keeps the point")]
    [DataRow(0.0001, 'f', 2, false, "0.00", DisplayName = "f of a value rounding to zero")]
    [DataRow(-0.0, 'f', 1, false, "-0.0", DisplayName = "f of negative zero")]
    [DataRow(1e22, 'f', 0, false, "10000000000000000000000", DisplayName = "f of a large value")]
    [DataRow(double.NegativeInfinity, 'F', 3, false, "-INF", DisplayName = "F of negative infinity")]
    [DataRow(double.PositiveInfinity, 'e', 3, false, "inf", DisplayName = "e of infinity")]
    [DataRow(15.0, 'e', 0, false, "2e+01", DisplayName = "e: 1.5 rounds half to even")]
    [DataRow(1.0, 'e', 0, true, "1.e+00", DisplayName = "e with # keeps the point")]
    [DataRow(0.0, 'E', 6, false, "0.000000E+00", DisplayName = "E of zero")]
    [DataRow(9.96, 'e', 1, false, "1.0e+01", DisplayName = "e rounding up to the next power of ten")]
    [DataRow(1.5e-300, 'e', 2, false, "1.50e-300", DisplayName = "e with a three-digit exponent")]
    [DataRow(0.0001, 'g', 6, false, "0.0001", DisplayName = "g keeps fixed down to 1e-4")]
    [DataRow(0.00001, 'g', 6, false, "1e-05", DisplayName = "g uses an exponent below 1e-4")]
    [DataRow(123456789.0, 'g', 6, false, "1.23457e+08", DisplayName = "g uses an exponent past the precision")]
    [DataRow(100000.0, 'g', 6, false, "100000", DisplayName = "g keeps fixed up to the precision")]
    [DataRow(1000000.0, 'G', 6, false, "1E+06", DisplayName = "G")]
    [DataRow(1.0, 'g', 6, true, "1.00000", DisplayName = "g with # keeps trailing zeroes")]
    [DataRow(0.0, 'g', 3, true, "0.00", DisplayName = "g of zero with #")]
    [DataRow(0.0, 'g', 6, false, "0", DisplayName = "g of zero")]
    [DataRow(0.0001234, 'g', 3, false, "0.000123", DisplayName = "g with leading zeroes")]
    [DataRow(9.99, 'g', 2, false, "10", DisplayName = "g rounding up to the next power of ten")]
    [DataRow(1e-320, 'g', 6, false, "9.99989e-321", DisplayName = "g of a subnormal")]
    [DataRow(1234.5, 'g', 0, false, "1e+03", DisplayName = "g with precision 0 is 1")]
    [DataRow(1500.0, 'g', 6, false, "1500", DisplayName = "g of a whole number with trailing zeroes in its digits")]
    [DataRow(-2.5, 'g', 6, false, "-2.5", DisplayName = "g of a negative value")]
    public void Format_Value_LaysOutAsPython(double value, char type, int precision, bool alternate, string expected)
    {
        Assert.AreEqual(expected, PythonFloatFormat.Format(value, type, precision, alternate));
    }

    [TestMethod]
    [DataRow(1.5, "1.5", DisplayName = "Shortest digits")]
    [DataRow(2.0, "2.0", DisplayName = "A whole number gains .0")]
    [DataRow(-0.0, "-0.0", DisplayName = "Negative zero")]
    [DataRow(0.0001, "0.0001", DisplayName = "Positional down to 1e-4")]
    [DataRow(0.00001, "1e-05", DisplayName = "Exponent below 1e-4")]
    [DataRow(1.5e-7, "1.5e-07", DisplayName = "A fraction of several digits in exponent form")]
    [DataRow(1e15, "1000000000000000.0", DisplayName = "Positional up to 1e16")]
    [DataRow(1e16, "1e+16", DisplayName = "Exponent from 1e16")]
    [DataRow(1.2345e20, "1.2345e+20", DisplayName = "A large value with a fraction")]
    [DataRow(2.8867513459481287, "2.8867513459481287", DisplayName = "Seventeen digits")]
    public void Repr_FiniteValue_IsPythonsRepr(double value, string expected)
    {
        Assert.AreEqual(expected, PythonFloatFormat.Repr(value));
    }
}
