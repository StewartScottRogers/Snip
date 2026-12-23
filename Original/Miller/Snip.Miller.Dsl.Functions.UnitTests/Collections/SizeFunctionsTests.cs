namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

// Expected values measured with mlr 6.24.0: mlr -n put 'end{print length(...)}' and so on.
[TestClass]
public sealed class SizeFunctionsTests
{
    [TestMethod]
    [DataRow("1", "1")]
    [DataRow("\"\"", "1")]
    [DataRow("absent", "0")]
    [DataRow("error", "0")]
    [DataRow("[1,2,3]", "3")]
    [DataRow("{\"a\":1}", "1")]
    [DataRow("{}", "0")]
    [DataRow("null", "1")]
    public void Length_Value_GivesMillersLength(string argument, string expected)
    {
        string result = CollectionsCalls.Run("length", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("1", "0")]
    [DataRow("\"\"", "0")]
    [DataRow("true", "0")]
    [DataRow("null", "0")]
    [DataRow("absent", "(absent)")]
    [DataRow("error", "(error)")]
    [DataRow("[]", "1")]
    [DataRow("{}", "1")]
    [DataRow("[1,[2,{\"a\":[3]}]]", "4")]
    [DataRow("{\"a\":{\"b\":1}}", "2")]
    [DataRow("{\"a\":null}", "1")]
    public void Depth_Value_GivesMillersDepth(string argument, string expected)
    {
        string result = CollectionsCalls.Run("depth", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Depth_CollectionHoldingError_GivesError()
    {
        MillerValue result = CollectionsCalls.Call("depth", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.Error]));

        Assert.AreSame(MillerValue.Error, result);
    }

    [TestMethod]
    [DataRow("1", "1")]
    [DataRow("\"\"", "1")]
    [DataRow("null", "0")]
    [DataRow("absent", "(absent)")]
    [DataRow("error", "(error)")]
    [DataRow("[]", "0")]
    [DataRow("[1,[2,3],{\"a\":{\"b\":1,\"c\":2}}]", "5")]
    public void Leafcount_Value_GivesMillersLeafCount(string argument, string expected)
    {
        string result = CollectionsCalls.Run("leafcount", argument);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Leafcount_ArrayHoldingError_CountsItAsALeaf()
    {
        MillerValue result = CollectionsCalls.Call("leafcount", MillerValue.FromArray([MillerValue.Error]));

        Assert.AreEqual(1L, result.IntValue);
    }

    /// <summary>mlr 6.24.0 stops with an internal coding error on this depth, as it does for an error inside; snip gives error (ADR-0102).</summary>
    [TestMethod]
    public void DepthAndLeafcount_CollectionHoldingBytes_GiveErrorAndCountIt()
    {
        MillerValue collection = MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromBytes("hi"u8.ToArray())]);

        Assert.AreSame(MillerValue.Error, CollectionsCalls.Call("depth", collection));
        Assert.AreEqual(2L, CollectionsCalls.Call("leafcount", collection).IntValue);
    }
}
