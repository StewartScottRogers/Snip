using System.Text;
using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.UnitTests.Calling;

/// <summary>
/// <see cref="JqValueDescription"/>. Answers measured from the pinned jq-1.8.2 binary's <c>number required</c> errors.
/// </summary>
[TestClass]
public sealed class JqValueDescriptionTests
{
    [TestMethod]
    [DataRow("\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"", "string (\"aaaaaaaaaaaaaaaaaaaaaaaa...\")")]
    [DataRow("[0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19]", "array ([0,1,2,3,4,5,6,7,8,9,10,1...])")]
    [DataRow("{\"key\":\"valuevaluevaluevaluevalue\"}", "object ({\"key\":\"valuevaluevalueva...})")]
    [DataRow("\"ééééééééééééééééééééé\"", "string (\"éééééééééééé...\")")]
    [DataRow("\"aééééééééééééééééééééé\"", "string (\"aééééééééééé...\")")]
    [DataRow("null", "null (null)")]
    [DataRow("true", "boolean (true)")]
    public void Describe_Value_MatchesJq(string json, string expected)
    {
        JqValue value = new JqInputReader([Encoding.UTF8.GetBytes(json)], new JqInputOptions(false, false, JqParserOptions.None)).Next().Value!;

        string actual = JqValueDescription.Describe(value);

        Assert.AreEqual(expected, actual);
    }
}
