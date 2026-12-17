namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's <c>min</c> and <c>max</c> over arrays and maps with values. Every expected value was measured with
/// mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.
/// </summary>
[TestClass]
public sealed class MinMaxCollectionsTests
{
    [TestMethod]
    public void Min_MapOfInts_GivesTheLeastValue()
    {
        MillerValue map = Map(("a", MillerValue.FromInt(3)), ("b", MillerValue.FromInt(1)));

        Assert.AreEqual("int 1", MathCalls.Format(MathCalls.Call("min", [map])));
    }

    [TestMethod]
    public void Max_MapOfIntAndString_GivesTheString()
    {
        MillerValue map = Map(("a", MillerValue.FromInt(3)), ("b", MillerValue.FromString("x")));

        Assert.AreEqual("string x", MathCalls.Format(MathCalls.Call("max", [map])));
    }

    [TestMethod]
    public void Min_NestedArray_RecursesIntoIt()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.FromInt(3), MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(0)])]);

        Assert.AreEqual("int 0", MathCalls.Format(MathCalls.Call("min", [array])));
    }

    [TestMethod]
    public void Max_NestedArrayAndInt_FoldsBoth()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.FromInt(3), MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(7)])]);

        Assert.AreEqual("int 7", MathCalls.Format(MathCalls.Call("max", [array, MillerValue.FromInt(2)])));
    }

    [TestMethod]
    public void Min_MapOfCollections_GivesAbsent()
    {
        MillerValue mapOfMap = Map(("a", Map(("b", MillerValue.FromInt(1)))));
        MillerValue mapOfArray = Map(("a", MillerValue.FromArray([MillerValue.FromInt(5)])));

        Assert.AreEqual("absent ", MathCalls.Format(MathCalls.Call("min", [mapOfMap])));
        Assert.AreEqual("absent ", MathCalls.Format(MathCalls.Call("min", [mapOfArray])));
    }

    [TestMethod]
    public void MaxAndMin_SignedZerosAndEmptyArray_GivesMillersAnswer()
    {
        Assert.AreEqual("float 0", MathCalls.Evaluate("max", "-0.0 0.0"));
        Assert.AreEqual("empty ", MathCalls.Evaluate("min", "emptyarray"));
    }

    private static MillerValue Map(params (string Name, MillerValue Value)[] entries)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in entries)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }
}
