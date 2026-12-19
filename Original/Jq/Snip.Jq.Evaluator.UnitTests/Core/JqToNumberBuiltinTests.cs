namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>tonumber</c>, which reads JSON number literals. Answers measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqToNumberBuiltinTests
{
    [TestMethod]
    [DataRow("[.[] | try tonumber catch .]", "[\"1\", \"1.000\", \" 1\", \"1 \", \"0x10\", \"1e3\", \"-5\", \".5\", \"nan\", \"infinity\", \"100000000000000000001\", \"+1\", \"1.\"]", "[1,1.000,\"string (\\\" 1\\\") cannot be parsed as a number\",\"string (\\\"1 \\\") cannot be parsed as a number\",\"string (\\\"0x10\\\") cannot be parsed as a number\",1E+3,-5,0.5,null,1.7976931348623157e+308,100000000000000000001,1,1]")]
    [DataRow("tonumber", "1.000", "1.000")]
    [DataRow("tonumber", "[1]", ": array ([1]) cannot be parsed as a number")]
    [DataRow("tonumber", "\"\"", ": string (\"\") cannot be parsed as a number")]
    [DataRow("tonumber", "\"a\\u0000\"", ": string (\"a\\u0000\") cannot be parsed as a number")]
    [DataRow("tonumber", "\"1\\u0000\"", ": string (\"1\\u0000\") cannot be parsed as a number")]
    [DataRow("tonumber", "null", ": null (null) cannot be parsed as a number")]
    public void Invoke_NumbersStringsAndOthers_MatchJq(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
