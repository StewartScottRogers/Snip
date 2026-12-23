using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class ShapeFunctionsTests
{
    [TestMethod]
    public void MinlenAndMaxlen_CountCodePointsOfEachText()
    {
        MillerValue mixed = Array(Text("a"), Text("bcd"), Number("12345"));

        Assert.AreEqual("1", Print("minlen", mixed));
        Assert.AreEqual("5", Print("maxlen", mixed));
        Assert.AreEqual("5", Print("maxlen", Map(("a", Text("h\u00e9llo")), ("b", Text("x")))));
    }

    [TestMethod]
    public void MinlenAndMaxlen_CollectionElement_MeasuresItsJsonText()
    {
        Assert.AreEqual("6", Print("minlen", Array(Numbers("1", "2"))));
        Assert.AreEqual("12", Print("maxlen", Array(Map(("a", Number("1"))))));
        Assert.AreEqual("16", Print("maxlen", Array(Array(Numbers("1"), Text("\u00e9")))));
        MillerValue nested = Map(("a", Map(("b", Array(Number("1"), Map(("c", Text("x\"y"))))))));
        Assert.AreEqual("78", Print("maxlen", Array(nested)));
    }

    [TestMethod]
    public void MinlenAndMaxlen_NoElements_GiveEmpty()
    {
        Assert.AreSame(MillerValue.Empty, Call("minlen", Array()));
        Assert.AreSame(MillerValue.Empty, Call("maxlen", Map()));
    }

    [TestMethod]
    public void SortCollection_MixedTypes_SortsNumbersBooleansStringsArraysMaps()
    {
        MillerValue mixed = Array(Number("5"), Number("2"), Text("a"), MillerValue.True, Text(""), Number("1.5"), Map(), Numbers("1"));

        Assert.AreEqual("[\n  1.5,\n  2,\n  5,\n  true,\n  \"\",\n  \"a\",\n  [1],\n  {}\n]", Print("sort_collection", mixed));
    }

    [TestMethod]
    public void SortCollection_GivesMillersOrder()
    {
        Assert.AreEqual("[1, 3]", Print("sort_collection", Map(("x", Number("3")), ("y", Number("1")))));
        Assert.AreEqual("[]", Print("sort_collection", Array()));
        Assert.AreEqual("[1, 2, 3]", Print("sort_collection", Numbers("3", "1", "2")));
        Assert.AreEqual("[\"B\", \"a\", \"b\"]", Print("sort_collection", Array(Text("b"), Text("B"), Text("a"))));
        Assert.AreEqual("[1, 1.0, false, true]", Print("sort_collection", Array(Number("1"), Number("1.0"), MillerValue.True, MillerValue.False)));
    }

    [TestMethod]
    public void SortCollection_ErrorAndAbsentElements_SortLast()
    {
        MillerValue sorted = Call("sort_collection", Array(MillerValue.Absent, MillerValue.Error, Map(), Number("2"), Number("1.5")));

        CollectionAssert.AreEqual(
            new[] { MillerValueKind.Float, MillerValueKind.Int, MillerValueKind.Map, MillerValueKind.Error, MillerValueKind.Absent },
            sorted.ArrayValue.Select(element => element.Kind).ToArray());
    }

    [TestMethod]
    public void Sparkline_Numbers_ScalesToEightTicks()
    {
        Assert.AreEqual("\u2581\u2582\u2583\u2584\u2585\u2586\u2587\u2588", Print("sparkline", Numbers("1", "2", "3", "4", "5", "6", "7", "8")));
        Assert.AreEqual("\u2581\u2581", Print("sparkline", Numbers("1", "1")));
        Assert.AreEqual("\u2581\u2588", Print("sparkline", Map(("a", Number("1")), ("b", Number("5")))));
        Assert.AreEqual("\u2581\u2588\u2585", Print("sparkline", Numbers("1", "2", "1.5")));
    }

    [TestMethod]
    public void Sparkline_EmptyOrNonNumeric()
    {
        Assert.AreSame(MillerValue.Empty, Call("sparkline", Array()));
        Assert.AreSame(MillerValue.Error, Call("sparkline", Array(Number("1"), Text("a"))));
        Assert.AreSame(MillerValue.Error, Call("sparkline", Array(Number("1"), Text(""))));
    }

    [TestMethod]
    public void Sparkline_InfiniteRange_GivesLowestTickWhereGoGivesTheSmallestInt() =>
        Assert.AreEqual("\u2581\u2581", Print("sparkline", Array(MillerValue.FromFloat(double.NegativeInfinity), MillerValue.FromFloat(double.PositiveInfinity))));

    [TestMethod]
    [DataRow(new[] { 1.0, double.NaN, 3.0 }, "\u2581\u2581\u2588", DisplayName = "a NaN after the first number leaves the range alone")]
    [DataRow(new[] { double.NaN, 2.0, 3.0 }, "\u2581\u2581\u2581", DisplayName = "a NaN that comes first is the range")]
    public void Sparkline_NaN_IsComparedAsGoDoes(double[] numbers, string expected) =>
        Assert.AreEqual(expected, Print("sparkline", Array([.. numbers.Select(MillerValue.FromFloat)])));
}
