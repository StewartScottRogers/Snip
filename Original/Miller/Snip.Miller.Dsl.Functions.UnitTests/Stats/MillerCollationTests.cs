using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

[TestClass]
public sealed class MillerCollationTests
{
    [TestMethod]
    public void Compare_Numbers_ComparesNumerically()
    {
        Assert.IsLessThan(0, MillerCollation.Compare(Number("2"), Number("10")));
        Assert.IsGreaterThan(0, MillerCollation.Compare(Number("2.5"), Number("2")));
        Assert.AreEqual(0, MillerCollation.Compare(Number("1"), Number("1.0")));
        Assert.AreEqual(0, MillerCollation.Compare(MillerValue.FromFloat(double.NaN), Number("1")));
    }

    [TestMethod]
    public void Compare_StringsByUtf8Bytes_PutsSupplementaryAfterPrivateUse() =>
        Assert.IsLessThan(0, MillerCollation.Compare(Text("\uE000"), Text("\U0001F600")));

    [TestMethod]
    public void Compare_SameRankCollections_AreEqual()
    {
        Assert.AreEqual(0, MillerCollation.Compare(Numbers("1"), Numbers("2")));
        Assert.AreEqual(0, MillerCollation.Compare(MillerValue.Absent, MillerValue.Absent));
    }

    [TestMethod]
    public void Compare_EmptyAndString_CompareAsText() =>
        Assert.IsLessThan(0, MillerCollation.Compare(MillerValue.Empty, Text("a")));
}
