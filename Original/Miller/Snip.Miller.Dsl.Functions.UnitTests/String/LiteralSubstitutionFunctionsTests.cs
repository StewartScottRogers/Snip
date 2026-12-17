namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class LiteralSubstitutionFunctionsTests
{
    [TestMethod]
    [DataRow("ssub", "s:a.b.c|s:.|s:X", "string:aXb.c")]
    [DataRow("gssub", "s:a.b.c|s:.|s:X", "string:aXbXc")]
    [DataRow("ssub", "s:abc|empty|s:X", "string:Xabc")]
    [DataRow("ssub", "s:abc|s:z|s:X", "string:abc")]
    [DataRow("gssub", "s:abc|empty|s:X", "string:XaXbXcX")]
    [DataRow("gssub", "s:aé|empty|s:-", "string:-a-é-")]
    [DataRow("gssub", "s:abc|s:b|empty", "string:ac")]
    [DataRow("ssub", "i:12|s:1|s:x", "error")]
    [DataRow("ssub", "absent|s:1|s:x", "absent")]
    [DataRow("ssub", "s:abc|s:b|absent", "absent")]
    [DataRow("gssub", "error|s:b|s:x", "error")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }
}
