namespace Snip.Jq.Json.Values;

[TestClass]
public sealed class JqArrayTests
{
    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(3, 1)]
    [DataRow(3, 3)]
    [DataRow(3, 6)]
    [DataRow(31, 31)]
    [DataRow(32, 0)]
    [DataRow(32, 32)]
    [DataRow(32, 40)]
    [DataRow(100, 57)]
    public void With_GivesTheChangedArrayAndLeavesTheFirstAsItWas(int length, int index)
    {
        JqArray original = Numbers(length);
        double[] expected = [.. Enumerable.Range(0, Math.Max(length, index + 1)).Select(position => position < length ? position : double.NaN)];
        expected[index] = -1;

        JqArray changed = original.With(index, new JqNumber(-1));

        CollectionAssert.AreEqual(expected, Read(changed));
        CollectionAssert.AreEqual(Read(Numbers(length)), Read(original));
    }

    [TestMethod]
    public void With_ChangedAgainAndAppendedTo_LeavesEveryEarlierArrayAsItWas()
    {
        JqArray first = Numbers(40).With(1, new JqNumber(-1));

        JqArray second = first.With(2, new JqNumber(-2));
        JqArray third = second.With(40, new JqNumber(-3));

        Assert.AreEqual(2.0, Read(first)[2]);
        Assert.AreEqual(40, second.Elements.Count);
        Assert.AreEqual(-2.0, Read(second)[2]);
        Assert.AreEqual(-3.0, Read(third)[40]);
        Assert.AreEqual(-1.0, Read(third)[1]);
    }

    [TestMethod]
    public void With_NegativeIndex_IsRefused() =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Numbers(1).With(-1, JqValue.Null));

    [TestMethod]
    [DataRow(0, 3)]
    [DataRow(31, 1)]
    [DataRow(32, 0)]
    [DataRow(32, 4)]
    [DataRow(32, 5)]
    [DataRow(100, 1)]
    public void Concat_PutsTheSecondAfterTheFirstAndLeavesBothAsTheyWere(int length, int added)
    {
        JqArray first = Numbers(length);
        JqArray second = Numbers(added);

        JqArray joined = first.Concat(second);

        CollectionAssert.AreEqual((double[])[.. Read(Numbers(length)), .. Read(Numbers(added))], Read(joined));
        CollectionAssert.AreEqual(Read(Numbers(length)), Read(first));
        CollectionAssert.AreEqual(Read(Numbers(added)), Read(second));
    }

    [TestMethod]
    public void Concat_AddedToAgainFromOneArray_LeavesEveryEarlierArrayAsItWas()
    {
        JqArray first = Numbers(40).Concat(Numbers(1));

        JqArray second = first.Concat(Numbers(2));
        JqArray third = first.Concat(Numbers(3));

        Assert.AreEqual(41, first.Elements.Count);
        CollectionAssert.AreEqual((double[])[.. Read(first), 0, 1], Read(second));
        CollectionAssert.AreEqual((double[])[.. Read(first), 0, 1, 2], Read(third));
    }

    private static JqArray Numbers(int length) => new(Enumerable.Range(0, length).Select(number => (JqValue)new JqNumber(number)));

    // A null element reads as NaN.
    private static double[] Read(JqArray array) => [.. array.Elements.Select(element => element is JqNumber number ? number.Value : double.NaN)];
}
