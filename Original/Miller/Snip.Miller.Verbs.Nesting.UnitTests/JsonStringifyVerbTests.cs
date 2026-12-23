using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class JsonStringifyVerbTests
{
    [TestMethod]
    [DataRow(new string[0], """{"a": "{\"x\": [1, {\"y\": 2}]}", "b": "[1, 2]", "c": "\"s\"", "d": "1.50", "e": "null"}""", DisplayName = "one line")]
    [DataRow(new[] { "--jvstack", "-f", "a,b" }, """{"a": "{\n  \"x\": [\n    1,\n    {\n      \"y\": 2\n    }\n  ]\n}", "b": "[1, 2]", "c": "s", "d": 1.50, "e": null}""", DisplayName = "several lines, named fields")]
    [DataRow(new[] { "--jvstack", "--no-jvstack", "-f", "a" }, """{"a": "{\"x\": [1, {\"y\": 2}]}", "b": [1, 2], "c": "s", "d": 1.50, "e": null}""", DisplayName = "the last flag wins")]
    public void Run_Value_BecomesItsJsonText(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(JsonStringifyVerb.Entry), """{"a":{"x":[1,{"y":2}]},"b":[1,2],"c":"s","d":1.50,"e":null}""", flags));
}
