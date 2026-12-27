using System.Runtime.InteropServices;

namespace Snip.Gdu.Report.Json;

/// <summary>JSON numbers read as gdu's jsonFloat and jsonUint read them.</summary>
[TestClass]
public sealed class GoJsonNumberTests
{
    [TestMethod]
    [DataRow("2.9", true, 2.9)]
    [DataRow("-5", true, -5.0)]
    [DataRow("1e400", false, 0.0)]
    [DataRow("x", false, 0.0)]
    public void TryGetFloat_ReadsFiniteFloats(string literal, bool read, double expected)
    {
        bool actual = new GoJsonNumber(literal).TryGetFloat(out double value);

        Assert.AreEqual(read, actual);
        Assert.AreEqual(expected, read ? value : 0.0);
    }

    [TestMethod]
    [DataRow("18446744073709551615", true, 18446744073709551615UL)]
    [DataRow("2.9", true, 2UL)]
    [DataRow("-1", false, 0UL)]
    [DataRow("1e400", false, 0UL)]
    public void TryGetUnsigned_ReadsIntegersThenNonNegativeFloats(string literal, bool read, ulong expected)
    {
        bool actual = new GoJsonNumber(literal).TryGetUnsigned(Architecture.X64, out ulong value);

        Assert.AreEqual((read, expected), (actual, value));
    }

    // Past 64 bits as gdu 6.0.0 merged hard links by these inode numbers on x64, and on arm64 (emulated).
    [TestMethod]
    [DataRow("1e20", Architecture.X64, 9223372036854775808UL)]
    [DataRow("18446744073709551616", Architecture.X64, 9223372036854775808UL)]
    [DataRow("1e19", Architecture.X64, 10000000000000000000UL)]
    [DataRow("1e20", Architecture.Arm64, ulong.MaxValue)]
    [DataRow("18446744073709551616", Architecture.Arm64, ulong.MaxValue)]
    [DataRow("1e19", Architecture.Arm64, 10000000000000000000UL)]
    public void TryGetUnsigned_PastSixtyFourBits_ConvertsAsGoDoesOnTheProcessor(string literal, Architecture architecture, ulong expected)
    {
        bool read = new GoJsonNumber(literal).TryGetUnsigned(architecture, out ulong value);

        Assert.AreEqual((true, expected), (read, value));
    }

    // Out of an int64's range as gdu 6.0.0 gave each: on x64 on Windows and Linux, and on arm64 (macOS, and Linux emulated).
    [TestMethod]
    [DataRow(2.9, Architecture.X64, 2L)]
    [DataRow(-2.9, Architecture.X64, -2L)]
    [DataRow(9223372036854774784.0, Architecture.X64, 9223372036854774784L)]
    [DataRow(9223372036854775808.0, Architecture.X64, long.MinValue)]
    [DataRow(-9223372036854775808.0, Architecture.X64, long.MinValue)]
    [DataRow(1e19, Architecture.X64, long.MinValue)]
    [DataRow(-1e300, Architecture.X64, long.MinValue)]
    [DataRow(-2.9, Architecture.Arm64, -2L)]
    [DataRow(9223372036854775808.0, Architecture.Arm64, long.MaxValue)]
    [DataRow(1e19, Architecture.Arm64, long.MaxValue)]
    [DataRow(-1e300, Architecture.Arm64, long.MinValue)]
    public void Truncate_RoundsTowardZero(double value, Architecture architecture, long expected) =>
        Assert.AreEqual(expected, GoJsonNumber.Truncate(value, architecture));
}
