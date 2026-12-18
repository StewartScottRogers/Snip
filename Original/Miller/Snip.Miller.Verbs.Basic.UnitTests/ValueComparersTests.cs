using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class ValueComparersTests
{
    private static readonly MillerValue[] CollationOrder =
    [
        MillerValue.FromInt(-1),
        MillerValue.FromFloat(0.5),
        MillerValue.InferFromText("2"),
        MillerValue.False,
        MillerValue.True,
        MillerValue.Empty,
        MillerValue.FromString("a"),
        MillerValue.FromArray([]),
        MillerValue.FromMap(new MillerMap()),
        MillerValue.Error,
        MillerValue.Null,
        MillerValue.Absent,
    ];

    [TestMethod]
    public void NumericAscending_EveryPair_FollowsMillersCollation()
    {
        for (int i = 0; i < CollationOrder.Length; i++)
        {
            for (int j = 0; j < CollationOrder.Length; j++)
            {
                int order = ValueComparers.NumericAscending(CollationOrder[i], CollationOrder[j]);

                Assert.AreEqual(i.CompareTo(j), order, $"{i} vs {j}");
            }
        }
    }

    [TestMethod]
    public void NumericAscending_SameKindsWithoutOrder_AreEqual()
    {
        Assert.AreEqual(0, ValueComparers.NumericAscending(MillerValue.FromArray([MillerValue.True]), MillerValue.FromArray([])));
        Assert.AreEqual(0, ValueComparers.NumericAscending(MillerValue.FromFloat(double.NaN), MillerValue.FromInt(1)));
        Assert.AreEqual(0, ValueComparers.NumericAscending(MillerValue.InferFromText("1.0"), MillerValue.InferFromText("1")));
    }

    [TestMethod]
    public void NumericDescending_Numbers_ReversesOrder()
    {
        int order = ValueComparers.NumericDescending(MillerValue.FromInt(1), MillerValue.FromInt(2));

        Assert.AreEqual(1, order);
    }

    [TestMethod]
    public void CaseFoldAscending_StringAgainstNumber_FoldsOnlyTheString()
    {
        Assert.IsLessThan(0, ValueComparers.CaseFoldAscending(MillerValue.FromString("B"), MillerValue.FromString("c")));
        Assert.IsLessThan(0, ValueComparers.CaseFoldAscending(MillerValue.InferFromText("0xF"), MillerValue.FromString("A")));
    }

    [TestMethod]
    [DataRow("a", "a", 0)]
    [DataRow("", "a", 1)]
    [DataRow("a", "", -1)]
    [DataRow("a2", "a10", 1)]
    [DataRow("a10", "a2", -1)]
    public void NaturalAscending_Texts_AnswerAsMiller(string left, string right, int expected)
    {
        int order = ValueComparers.NaturalAscending(MillerValue.InferFromText(left), MillerValue.InferFromText(right));

        Assert.AreEqual(expected, order);
    }
}
