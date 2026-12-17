namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Miller's <c>joink</c>, <c>joinv</c> and <c>joinkv</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class JoinFunctionsTests
{
    private static readonly MillerValue AbMap = ConversionCalls.Map(("a", MillerValue.FromInt(1)), ("b", MillerValue.FromInt(2)));

    private static readonly MillerValue Array789 = ConversionCalls.Array(MillerValue.FromInt(7), MillerValue.FromInt(8), MillerValue.FromInt(9));

    [TestMethod]
    public void Evaluate_JoinkOfMap_JoinsTheKeys()
    {
        Assert.AreEqual("string a,b", ConversionCalls.Call("joink", AbMap, ConversionCalls.S(",")));
    }

    [TestMethod]
    public void Evaluate_JoinkOfArray_JoinsOneUpIndices()
    {
        Assert.AreEqual("string 1-2-3", ConversionCalls.Call("joink", Array789, ConversionCalls.S("-")));
    }

    [TestMethod]
    [DataRow("map|s:,", "empty ")]
    [DataRow("s:abc|s:,", "error (error)")]
    [DataRow("absent|s:,", "error (error)")]
    [DataRow("map|1", "error (error)")]
    [DataRow("map|empty", "error (error)")]
    [DataRow("map|absent", "error (error)")]
    public void Evaluate_JoinkOfOther_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("joink", arguments));
    }

    [TestMethod]
    public void Evaluate_JoinvOfMapWithNestedMap_WritesTheNestedMapAsJson()
    {
        MillerValue map = ConversionCalls.Map(("a", MillerValue.FromInt(1)), ("b", ConversionCalls.Map(("x", MillerValue.FromInt(2)))));

        Assert.AreEqual("string 1,{\n  \"x\": 2\n}", ConversionCalls.Call("joinv", map, ConversionCalls.S(",")));
    }

    [TestMethod]
    public void Evaluate_JoinvOfArray_JoinsTheValues()
    {
        MillerValue array = ConversionCalls.Array(MillerValue.FromInt(1), ConversionCalls.S("x"), ConversionCalls.Array(MillerValue.FromInt(2), MillerValue.FromInt(3)), MillerValue.Absent);

        Assert.AreEqual("string 1;x;[2, 3];(absent)", ConversionCalls.Call("joinv", array, ConversionCalls.S(";")));
    }

    [TestMethod]
    public void Evaluate_JoinvWithEmptySeparator_Concatenates()
    {
        Assert.AreEqual("string 12", ConversionCalls.Call("joinv", AbMap, MillerValue.Empty));
    }

    [TestMethod]
    [DataRow("s:abc|s:,", "error (error)")]
    [DataRow("map|3", "error (error)")]
    [DataRow("map|s:,", "empty ")]
    public void Evaluate_JoinvOfOther_GivesMillersValue(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("joinv", arguments));
    }

    [TestMethod]
    public void Evaluate_JoinkvOfMap_JoinsThePairs()
    {
        Assert.AreEqual("string a=1,b=2", ConversionCalls.Call("joinkv", AbMap, ConversionCalls.S("="), ConversionCalls.S(",")));
    }

    [TestMethod]
    public void Evaluate_JoinkvOfArray_PairsOneUpIndicesWithValues()
    {
        MillerValue array = ConversionCalls.Array(MillerValue.FromInt(7), MillerValue.FromInt(8));

        Assert.AreEqual("string 1:7;2:8", ConversionCalls.Call("joinkv", array, ConversionCalls.S(":"), ConversionCalls.S(";")));
    }

    [TestMethod]
    [DataRow("map|empty|s:,", "error (error)")]
    [DataRow("map|s:=|empty", "error (error)")]
    [DataRow("map|1|s:,", "error (error)")]
    [DataRow("map|s:=|2", "error (error)")]
    [DataRow("3|s:=|s:,", "error (error)")]
    public void Evaluate_JoinkvOfOther_GivesError(string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate("joinkv", arguments));
    }
}
