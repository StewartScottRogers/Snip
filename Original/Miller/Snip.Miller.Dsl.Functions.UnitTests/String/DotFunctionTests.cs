namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class DotFunctionTests
{
    [TestMethod]
    [DataRow("s:a|s:b", "string:ab")]
    [DataRow("i:1|i:2", "string:12")]
    [DataRow("s:a|absent", "string:a")]
    [DataRow("absent|absent", "absent")]
    [DataRow("empty|absent", "empty")]
    [DataRow("absent|empty", "empty")]
    [DataRow("empty|empty", "empty")]
    [DataRow("i:1|empty", "string:1")]
    [DataRow("empty|i:3", "string:3")]
    [DataRow("absent|f:2.5", "string:2.5")]
    [DataRow("absent|s:x", "string:x")]
    [DataRow("true|s:x", "string:truex")]
    [DataRow("f:1.5|s:x", "string:1.5x")]
    [DataRow("error|s:x", "error")]
    [DataRow("s:x|error", "error")]
    [DataRow("error|absent", "error")]
    [DataRow("absent|error", "error")]
    [DataRow("error|empty", "error")]
    [DataRow("empty|error", "error")]
    [DataRow("error|error", "error")]
    public void Dot_Scalars_GivesMeasuredValue(string operands, string expected)
    {
        string result = StringCalls.CallAndDescribe(".", operands);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("map|s:a", "absent")]
    [DataRow("map1|i:1", "absent")]
    [DataRow("map|f:1.5", "absent")]
    [DataRow("map|true", "absent")]
    [DataRow("map|empty", "absent")]
    [DataRow("map|absent", "absent")]
    [DataRow("map|error", "absent")]
    [DataRow("map|map1", "absent")]
    [DataRow("map|arr1", "absent")]
    [DataRow("map|b:a", "absent")]
    [DataRow("arr1|s:x", "error")]
    [DataRow("arr1|empty", "error")]
    [DataRow("arr|absent", "error")]
    [DataRow("arr1|error", "error")]
    [DataRow("arr1|map", "error")]
    [DataRow("arr|arr1", "error")]
    [DataRow("arr1|b:a", "error")]
    [DataRow("s:a|map", "error")]
    [DataRow("i:1|map1", "error")]
    [DataRow("true|map", "error")]
    [DataRow("f:1.5|arr1", "error")]
    [DataRow("s:x|arr", "error")]
    [DataRow("empty|map", "absent")]
    [DataRow("absent|map1", "absent")]
    [DataRow("error|map", "absent")]
    [DataRow("empty|arr1", "absent")]
    [DataRow("absent|arr1", "absent")]
    [DataRow("error|arr", "absent")]
    [DataRow("b:a|map", "error")]
    [DataRow("b:|arr1", "error")]
    public void Dot_MapOrArray_GivesMeasuredValue(string operands, string expected)
    {
        string result = StringCalls.CallAndDescribe(".", operands);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("b:a|b:b", "bytes:6162")]
    [DataRow("b:a|b:", "bytes:61")]
    [DataRow("b:|b:", "bytes:")]
    [DataRow("b:a|s:", "bytes:61")]
    [DataRow("b:a|empty", "bytes:61")]
    [DataRow("empty|b:a", "bytes:61")]
    [DataRow("b:a|absent", "bytes:61")]
    [DataRow("absent|b:a", "bytes:61")]
    [DataRow("b:|absent", "bytes:")]
    [DataRow("absent|b:", "bytes:")]
    [DataRow("b:|empty", "bytes:")]
    [DataRow("empty|b:", "bytes:")]
    [DataRow("b:a|s:x", "error")]
    [DataRow("s:x|b:a", "error")]
    [DataRow("s:[|b:", "error")]
    [DataRow("b:|s:x", "error")]
    [DataRow("b:a|i:1", "error")]
    [DataRow("i:1|b:a", "error")]
    [DataRow("b:a|f:1.5", "error")]
    [DataRow("f:1.5|b:a", "error")]
    [DataRow("b:a|true", "error")]
    [DataRow("true|b:a", "error")]
    [DataRow("b:a|error", "error")]
    [DataRow("error|b:a", "error")]
    [DataRow("error|b:", "error")]
    public void Dot_Bytes_GivesMeasuredValue(string operands, string expected)
    {
        string result = StringCalls.CallAndDescribe(".", operands);

        Assert.AreEqual(expected, result);
    }
}
