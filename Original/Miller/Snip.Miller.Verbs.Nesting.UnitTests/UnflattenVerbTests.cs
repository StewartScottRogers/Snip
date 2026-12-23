using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class UnflattenVerbTests
{
    [TestMethod]
    [DataRow(new string[0], """{"a": [1, 2], "b": {"x": 3}, "c": {}, "e:1": 4}""", DisplayName = "every field")]
    [DataRow(new[] { "-f", "a" }, """{"a": [1, 2], "b.x": 3, "c": {}, "e:1": 4}""", DisplayName = "a named field")]
    [DataRow(new[] { "-s", ":" }, """{"a.1": 1, "a.2": 2, "b.x": 3, "c": {}, "e": [4]}""", DisplayName = "a separator")]
    public void Run_FlatFields_AreNested(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(UnflattenVerb.Entry), """{"a.1":1,"a.2":2,"b.x":3,"c":"{}","e:1":4}""", flags));

    [TestMethod]
    public void Run_NameThatSplitsIntoAnEmptyKey_WarnsAndStays()
    {
        VerbTestRun run = new(UnflattenVerb.Entry);

        string output = JsonVerbRun.Run(run, """{"a..b":1}""");

        Assert.AreEqual("""{"a..b": 1}""", output);
        Assert.AreEqual("mlr: field name \"a..b\" contains separator \".\" but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.\n", run.StandardError.ToString());
    }

    [TestMethod]
    public void Run_NamedFieldThatCannotBeNested_StopsAsMillerDoes()
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => JsonVerbRun.Run(new VerbTestRun(UnflattenVerb.Entry), """{"a.":1}""", "-f", "a"));

        Assert.AreEqual("Internal coding error detected at file mlrmap_flatten_unflatten.go line 249\n", exception.StandardErrorText);
    }
}
