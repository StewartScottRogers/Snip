namespace Snip.Gdu.Analysis;

[TestClass]
public sealed class NaturalOrderTests
{
    [TestMethod]
    [DataRow("f2", "f10", -1)]
    [DataRow("f10", "f2", 1)]
    [DataRow("F1", "d1", -1)]
    [DataRow("a", "a", 0)]
    [DataRow("", "abc", -1)]
    [DataRow("abc", "", 1)]
    [DataRow("a", "b", -1)]
    [DataRow("1a", "1b", -1)]
    [DataRow("x01", "x1", -1)]
    [DataRow("x1", "x01", 1)]
    [DataRow("x1y", "x01y", 0)]
    [DataRow("x1y", "x1", 1)]
    [DataRow("x01y2", "x1y10", -1)]
    [DataRow("a1", "ab", -1)]
    [DataRow("ab", "a1", 1)]
    [DataRow("é", "z", 1)]
    public void Compare_TwoNames_OrdersAsMaruelNatural(string first, string second, int expectedSign)
    {
        Assert.AreEqual(expectedSign, Math.Sign(NaturalOrder.Compare(first, second)));
    }

    [TestMethod]
    [DataRow("n99999999999999999999", "n100000000000000000000", -1)]
    [DataRow("n100000000000000000000", "n99999999999999999999", 1)]
    [DataRow("n000000000000000000000000001", "n2", -1)]
    [DataRow("n0000000000000000000000000000", "n0", 1)]
    [DataRow("n0", "n99999999999999999999", -1)]
    [DataRow("n00000000000000000000000000000a", "n0b", -1)]
    [DataRow("n00000000000000000000000000000a", "n0", 1)]
    [DataRow("n29999999999999999999", "n29999999999999999998", 1)]
    public void Compare_NumbersPastUInt64_ComparesTheDigitsWithoutLeadingZeros(string first, string second, int expectedSign)
    {
        Assert.AreEqual(expectedSign, Math.Sign(NaturalOrder.Compare(first, second)));
    }

    [TestMethod]
    public void Compare_NumbersFurtherApartThanInt64_KeepsGosWrappedDifference()
    {
        Assert.AreEqual(1, Math.Sign(NaturalOrder.Compare("0", "9223372036854775809")));
    }

    [TestMethod]
    public void Compare_NamesThatAreNotUtf8_ComparesTheirBytes()
    {
        Assert.AreEqual(-1, Math.Sign(NaturalOrder.Compare("x\uDCFE", "x\uDCFF")));
        Assert.AreEqual(-1, Math.Sign(NaturalOrder.Compare("x\uFFFD", "x\uDCFE")));
        Assert.AreEqual(-1, Math.Sign(NaturalOrder.Compare("x\uDC80", "x\u00E9")));
    }

    [TestMethod]
    public void Compare_NullName_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => NaturalOrder.Compare(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => NaturalOrder.Compare("a", null!));
    }
}
