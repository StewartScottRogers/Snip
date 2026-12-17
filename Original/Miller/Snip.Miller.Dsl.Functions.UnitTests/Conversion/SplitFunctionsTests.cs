namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Miller's split functions. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...); print ...}'</c>.</summary>
[TestClass]
public sealed class SplitFunctionsTests
{
    [TestMethod]
    [DataRow("splitax", "s:3,4,5|s:,", "array [\"3\", \"4\", \"5\"]")]
    [DataRow("splitax", "s:|s:,", "array []")]
    [DataRow("splitax", "empty|s:,", "array []")]
    [DataRow("splitax", "3.5|s:.", "array [\"3\", \"5\"]")]
    [DataRow("splitax", "true|s:,", "array [\"true\"]")]
    [DataRow("splitax", "map|s:,", "array [\"{}\"]")]
    [DataRow("splitax", "345|empty", "error (error)")]
    [DataRow("splitax", "s:a,b|1", "error (error)")]
    [DataRow("splitax", "absent|s:,", "absent ")]
    [DataRow("splitax", "error|s:,", "error (error)")]
    [DataRow("splita", "s:3,abc,0x10,1.5,,017|s:,", "array [3, \"abc\", 16, 1.5, \"\", \"017\"]")]
    [DataRow("splita", "absent|s:,", "absent ")]
    [DataRow("splita", "s:|s:,", "array []")]
    public void Evaluate_SplitToArray_GivesMillersArray(string name, string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate(name, arguments));
    }

    [TestMethod]
    public void Evaluate_SplitaPiece_IsInferredAsFromData()
    {
        MillerValue result = Call("splita", ConversionCalls.S("3,4"), ConversionCalls.S(","));

        Assert.AreEqual(MillerValueKind.Int, result.ArrayValue[0].Kind);
    }

    [TestMethod]
    [DataRow("splitnv", "s:3,abc,|s:,", "map {\n  \"1\": 3,\n  \"2\": \"abc\",\n  \"3\": \"\"\n}")]
    [DataRow("splitnv", "s:|s:,", "map {}")]
    [DataRow("splitnv", "3|s:,", "error (error)")]
    [DataRow("splitnv", "s:a|1", "error (error)")]
    [DataRow("splitnv", "s:a,b|empty", "error (error)")]
    [DataRow("splitnv", "absent|s:,", "error (error)")]
    [DataRow("splitnvx", "s:3,4|s:,", "map {\n  \"1\": \"3\",\n  \"2\": \"4\"\n}")]
    [DataRow("splitkv", "s:a=3,b=4,c|s:=|s:,", "map {\n  \"a\": 3,\n  \"b\": 4,\n  \"3\": \"c\"\n}")]
    [DataRow("splitkv", "s:a=1=2,b|s:=|s:,", "map {\n  \"a\": \"1=2\",\n  \"2\": \"b\"\n}")]
    [DataRow("splitkv", "s:a=1,a=2|s:=|s:,", "map {\n  \"a\": 2\n}")]
    [DataRow("splitkv", "s:|s:=|s:,", "map {}")]
    [DataRow("splitkv", "3|s:=|s:,", "error (error)")]
    [DataRow("splitkv", "s:a=1|empty|s:,", "error (error)")]
    [DataRow("splitkv", "s:a=1|s:=|empty", "error (error)")]
    [DataRow("splitkv", "s:a=1|1|s:,", "error (error)")]
    [DataRow("splitkv", "s:a=1|s:=|1", "error (error)")]
    [DataRow("splitkv", "absent|s:=|s:,", "error (error)")]
    [DataRow("splitkvx", "s:a=3,b=4,c|s:=|s:,", "map {\n  \"a\": \"3\",\n  \"b\": \"4\",\n  \"3\": \"c\"\n}")]
    public void Evaluate_SplitToMap_GivesMillersMap(string name, string arguments, string expected)
    {
        Assert.AreEqual(expected, ConversionCalls.Evaluate(name, arguments));
    }

    [TestMethod]
    public void Evaluate_SplitnvxPiece_StaysAString()
    {
        MillerValue result = Call("splitnvx", ConversionCalls.S("3,4"), ConversionCalls.S(","));

        Assert.AreEqual(MillerValueKind.String, result.MapValue.Get("1").Kind);
    }

    private static MillerValue Call(string name, params MillerValue[] arguments) =>
        MillerFunctionRegistrars.CreateRegistry().Resolve(name, arguments.Length).Implementation!(
            new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
}
