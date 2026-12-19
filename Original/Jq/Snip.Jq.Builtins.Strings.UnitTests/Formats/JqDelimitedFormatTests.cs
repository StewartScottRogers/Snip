namespace Snip.Jq.Builtins.Strings.UnitTests.Formats;

/// <summary><c>@csv</c> and <c>@tsv</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqDelimitedFormatTests
{
    [TestMethod]
    [DataRow("@csv", "[1,\"a\\\"b\",null,true,false,1.5,\"x,y\"]", "\"1,\\\"a\\\"\\\"b\\\",,true,false,1.5,\\\"x,y\\\"\"")]
    [DataRow("@tsv", "[1,\"a\\tb\\\\c\\r\\n\",null,true]", "\"1\\ta\\\\tb\\\\\\\\c\\\\r\\\\n\\t\\ttrue\"")]
    [DataRow("@csv, @tsv", "[\"\\u0000\"]", "\"\\\"\\\\0\\\"\"\n\"\\\\0\"")]
    [DataRow("@csv, @tsv", "[nan]", "\"\"\n\"\"")]
    [DataRow("@csv", "[]", "\"\"")]
    [DataRow("@csv", "[[1]]", ": array ([1]) is not valid in a csv row")]
    [DataRow("@tsv", "[{}]", ": object ({}) is not valid in a csv row")]
    [DataRow("@csv", "\"a\"", ": string (\"a\") cannot be csv-formatted, only array")]
    [DataRow("@tsv", "{}", ": object ({}) cannot be tsv-formatted, only array")]
    public void Format_Input_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
