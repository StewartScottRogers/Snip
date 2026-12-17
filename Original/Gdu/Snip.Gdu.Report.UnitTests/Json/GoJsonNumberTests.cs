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
        bool actual = new GoJsonNumber(literal).TryGetUnsigned(out ulong value);

        Assert.AreEqual((read, expected), (actual, value));
    }

    [TestMethod]
    public void Truncate_RoundsTowardZero() => Assert.AreEqual((2L, -2L), (GoJsonNumber.Truncate(2.9), GoJsonNumber.Truncate(-2.9)));
}
