namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary><c>trim</c>, <c>ltrim</c> and <c>rtrim</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqTrimBuiltinTests
{
    [TestMethod]
    [DataRow("trim, ltrim, rtrim", "\" \\t\\n a b \\r\\u00a0\\u3000\"", "\"a b\"\n\"a b \\r\u00a0\u3000\"\n\" \\t\\n a b\"")]
    [DataRow("trim, ltrim, rtrim", "\"   \"", "\"\"\n\"\"\n\"\"")]
    [DataRow("trim", "\"\\u200b x\\u200b\"", "\"\u200b x\u200b\"")]
    [DataRow("trim", "\"\\u0085x\\u180e\"", "\"x\u180e\"")]
    [DataRow("trim", "1", ": trim input must be a string")]
    [DataRow("ltrim", "[]", ": trim input must be a string")]
    [DataRow("rtrim", "{}", ": trim input must be a string")]
    public void Invoke_Input_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
