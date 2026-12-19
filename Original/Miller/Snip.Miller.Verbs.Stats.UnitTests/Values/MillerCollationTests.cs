using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

[TestClass]
public sealed class MillerCollationTests
{
    [TestMethod]
    public void Compare_StringAndBytes_StringSortsFirst()
    {
        int order = MillerCollation.Compare(MillerValue.FromString("z"), MillerValue.FromBytes([0]));

        Assert.AreEqual(-1, order);
    }

    [TestMethod]
    public void Compare_BytesAndArray_BytesSortFirst()
    {
        int order = MillerCollation.Compare(MillerValue.FromBytes([0]), MillerValue.FromArray([]));

        Assert.AreEqual(-1, order);
    }

    [TestMethod]
    public void Compare_TwoBytes_CompareByteByByte()
    {
        int order = MillerCollation.Compare(MillerValue.FromBytes([1, 255]), MillerValue.FromBytes([2]));

        Assert.AreEqual(-1, order);
    }

    [TestMethod]
    public void Compare_TrueAndFalse_FalseSortsFirst()
    {
        int order = MillerCollation.Compare(MillerValue.True, MillerValue.False);

        Assert.IsGreaterThan(0, order);
    }

    [TestMethod]
    public void Compare_TwoMaps_AreEqual()
    {
        int order = MillerCollation.Compare(MillerValue.FromMap(new MillerMap()), MillerValue.FromMap(new MillerMap()));

        Assert.AreEqual(0, order);
    }

    [TestMethod]
    [DataRow(1.5, 2L, -1)]
    [DataRow(2.5, 2L, 1)]
    [DataRow(2.0, 2L, 0)]
    public void Compare_FloatAndInt_ComparesNumerically(double left, long right, int expected)
    {
        int order = MillerCollation.Compare(MillerValue.FromFloat(left), MillerValue.FromInt(right));

        Assert.AreEqual(expected, order);
    }

    [TestMethod]
    public void Compare_NumberAndString_NumberSortsFirst()
    {
        int order = MillerCollation.Compare(MillerValue.FromInt(9), MillerValue.FromString("a"));

        Assert.AreEqual(-1, order);
    }

    [TestMethod]
    public void Compare_Strings_CompareOrdinally()
    {
        int order = MillerCollation.Compare(MillerValue.FromString("b"), MillerValue.FromString("a"));

        Assert.AreEqual(1, order);
    }
}
