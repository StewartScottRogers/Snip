namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>How a type error cuts a long value, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqTypeErrorTextTests
{
    [TestMethod]
    [DataRow("\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"", ": string (\"aaaaaaaaaaaaaaaaaaaaaaaa...\") cannot be csv-formatted, only array")]
    [DataRow("{\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\":1}", ": object ({\"aaaaaaaaaaaaaaaaaaaaaaa...}) cannot be csv-formatted, only array")]
    [DataRow("\"ééééééééééééééééééééé\"", ": string (\"éééééééééééé...\") cannot be csv-formatted, only array")]
    [DataRow("\"aéééééééééééééééééééé\"", ": string (\"aééééééééééé...\") cannot be csv-formatted, only array")]
    [DataRow("12345678901234567890123456789012", ": number (12345678901234567890123456...) cannot be csv-formatted, only array")]
    public void For_LongValue_CutAsJqCutsIt(string input, string expected)
    {
        string actual = StringsProgramRunner.Run("@csv", input);

        Assert.AreEqual(expected, actual);
    }
}
