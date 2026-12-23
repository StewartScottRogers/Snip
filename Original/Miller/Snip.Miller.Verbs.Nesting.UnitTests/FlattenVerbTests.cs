using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class FlattenVerbTests
{
    private const string Nested = """{"a":{"b":1,"c":[1,{"d":2}]},"e":{},"f":[],"g":"x","a.b":7}""";

    [TestMethod]
    [DataRow(new string[0], """{"a.b": 7, "a.c.1": 1, "a.c.2.d": 2, "e": "{}", "f": "[]", "g": "x"}""", DisplayName = "every field")]
    [DataRow(new[] { "-f", "a" }, """{"a.b": 7, "a.c.1": 1, "a.c.2.d": 2, "e": {}, "f": [], "g": "x"}""", DisplayName = "a named field")]
    [DataRow(new[] { "-f", "a", "-s", ":" }, """{"a:b": 1, "a:c:1": 1, "a:c:2:d": 2, "e": {}, "f": [], "g": "x", "a.b": 7}""", DisplayName = "a separator")]
    [DataRow(new[] { "-s", "" }, """{"a.b": 7, "a.c.1": 1, "a.c.2.d": 2, "e": "{}", "f": "[]", "g": "x"}""", DisplayName = "an empty separator is the run's")]
    [DataRow(new[] { "-f", "" }, """{"a": {"b": 1, "c": [1, {"d": 2}]}, "e": {}, "f": [], "g": "x", "a.b": 7}""", DisplayName = "no name")]
    public void Run_NestedFields_AreSpread(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(FlattenVerb.Entry), Nested, flags));

    [TestMethod]
    [DataRow(new string[0], """{"a@b": 1}""")]
    [DataRow(new[] { "-s", ":" }, """{"a:b": 1}""")]
    public void Run_RunSeparator_IsUsedUnlessTheVerbNamesOne(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(FlattenVerb.Entry) { FlattenSeparator = "@" }, """{"a":{"b":1}}""", flags));

    [TestMethod]
    [DataRow("-f")]
    [DataRow("-s")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr flatten: option \"{flag}\" missing argument(s)\n", new VerbTestRun(FlattenVerb.Entry).Parse(flag).StandardError);
}
