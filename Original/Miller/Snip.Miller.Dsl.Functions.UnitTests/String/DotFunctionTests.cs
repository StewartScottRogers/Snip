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
    [DataRow("s:a|map", "error")]
    [DataRow("true|s:x", "string:truex")]
    [DataRow("f:1.5|s:x", "string:1.5x")]
    [DataRow("error|s:x", "error")]
    [DataRow("s:x|error", "error")]
    [DataRow("empty|map", "absent")]
    [DataRow("absent|arr1", "absent")]
    [DataRow("error|map", "absent")]
    [DataRow("map|empty", "absent")]
    [DataRow("map|s:a", "error")]
    public void Dot_Operands_GivesMeasuredValue(string operands, string expected)
    {
        string result = StringCalls.CallAndDescribe(".", operands);

        Assert.AreEqual(expected, result);
    }
}
