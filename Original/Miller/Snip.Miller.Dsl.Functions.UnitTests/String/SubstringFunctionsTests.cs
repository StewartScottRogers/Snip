namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SubstringFunctionsTests
{
    [TestMethod]
    [DataRow("substr", "s:hello|i:1|i:3", "string:ell")]
    [DataRow("substr0", "s:hello|i:1|i:3", "string:ell")]
    [DataRow("substr0", "i:12345|i:-2|i:-1", "string:45")]
    [DataRow("substr0", "s:hello|i:-1|i:-1", "string:o")]
    [DataRow("substr0", "s:hello|empty|i:1", "string:e")]
    [DataRow("substr1", "s:hello|i:1|i:3", "string:hel")]
    [DataRow("substr1", "s:héllo|i:2|i:2", "string:é")]
    [DataRow("substr1", "s:hello|i:-2|i:-1", "string:lo")]
    [DataRow("substr1", "s:hello|i:3|i:1", "empty")]
    [DataRow("substr1", "s:hello|i:0|i:2", "string:he")]
    [DataRow("substr1", "s:hello|i:4|i:10", "string:lo")]
    [DataRow("substr1", "s:hello|i:-10|i:2", "string:he")]
    [DataRow("substr1", "s:hello|empty|i:2", "string:he")]
    [DataRow("substr1", "s:hello|i:2|empty", "string:ello")]
    [DataRow("substr1", "s:hello|s:x|i:2", "error")]
    [DataRow("substr1", "s:hello|i:1|s:x", "error")]
    [DataRow("substr1", "s:hello|f:1.5|i:2", "error")]
    [DataRow("substr1", "s:hello|absent|i:2", "absent")]
    [DataRow("substr1", "s:hello|i:1|absent", "absent")]
    [DataRow("substr1", "absent|i:1|i:2", "absent")]
    [DataRow("substr1", "error|i:1|i:2", "error")]
    [DataRow("substr1", "i:12345|i:2|i:3", "string:23")]
    [DataRow("substr1", "empty|i:1|i:2", "empty")]
    [DataRow("substr1", "map|i:1|i:2", "string:{}")]
    [DataRow("substr1", "map1|i:1|i:2", "error")]
    [DataRow("substr1", "true|i:1|i:2", "string:tr")]
    [DataRow("contains", "s:abc|s:b", "boolean:true")]
    [DataRow("contains", "s:abc|empty", "boolean:true")]
    [DataRow("contains", "empty|empty", "boolean:true")]
    [DataRow("contains", "i:123|i:2", "boolean:true")]
    [DataRow("contains", "absent|s:a", "absent")]
    [DataRow("contains", "s:abc|absent", "boolean:false")]
    [DataRow("contains", "error|s:a", "error")]
    [DataRow("contains", "s:abc|map", "error")]
    [DataRow("contains", "map|s:a", "error")]
    [DataRow("index", "s:abcde|s:cd", "int:3")]
    [DataRow("index", "s:héllo|s:l", "int:3")]
    [DataRow("index", "s:abc|s:z", "int:-1")]
    [DataRow("index", "i:12345|i:34", "int:3")]
    [DataRow("index", "absent|s:a", "absent")]
    [DataRow("index", "s:abc|absent", "int:-1")]
    [DataRow("index", "error|s:a", "error")]
    [DataRow("index", "s:abc|arr1", "error")]
    [DataRow("index", "arr|s:a", "error")]
    [DataRow("index", "empty|empty", "int:1")]
    [DataRow("index", "s:abc|empty", "int:1")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }
}
