namespace Snip.Conformance.Miller;

/// <summary>Compares the verbs that group, order or split by the text of a map or an array with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerNestedValueTextDifferentialTests
{
    // Each text a string spells out is also the text of a map or an array, which mlr groups with it.
    private const string Expression =
        "emit1 {\"a\":{\"x\":[$a,$b,$c,$d,$e,true,\"\",\"\\b\\f\\\"\\\\\"],\"y\":$a,\"z\":0.1+0.2,\"n\":{\"q\":[[1],{}]}}};" +
        "emit1 {\"a\":{\"x\":31}};emit1 {\"a\":{\"x\":$a}};emit1 {\"a\":[1,[2]]};emit1 {\"a\":[\"1\",{}]};emit1 {\"a\":[1,2]};emit1 {\"a\":\"[1, 2]\"};" +
        "emit1 {\"a\":{\"b\":[1]}};emit1 {\"a\":\"{\\n  \\\"b\\\": [1]\\n}\"};emit1 {\"a\":{}};emit1 {\"a\":\"{}\"};emit1 {\"a\":7}";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("uniq", "-a")]
    [DataRow("uniq", "-g", "a", "-c")]
    [DataRow("count-distinct", "-f", "a")]
    [DataRow("count-distinct", "-u", "-f", "a")]
    [DataRow("sort", "-f", "a")]
    [DataRow("sort", "-cr", "a")]
    [DataRow("sort", "-t", "a")]
    [DataRow("head", "-n", "1", "-g", "a")]
    [DataRow("top", "-f", "a", "-g", "a")]
    [DataRow("stats1", "-a", "mode,antimode,distinct_count,minlen,maxlen", "-f", "a")]
    [DataRow("nest", "--ivar", ";", "-f", "a")]
    [DataRow("nest", "--explode", "--values", "--across-records", "-f", "a", "--nested-fs", ",")]
    [DataRow("group-by", "a")]
    [DataRow("decimate", "-n", "2", "-g", "a")]
    [DataRow("gap", "-g", "a")]
    [DataRow("grep", "31")]
    [DataRow("grep", "-a", "^\\[1, 2\\]$")]
    [DataRow("describe")]
    [DataRow("count-similar", "-g", "a")]
    [DataRow("rank", "-f", "a")]
    [DataRow("rank", "--sorted", "-f", "a", "-g", "a")]
    [DataRow("most-frequent", "-f", "a")]
    [DataRow("least-frequent", "-f", "a")]
    [DataRow("sparsify", "-s", "{}")]
    [DataRow("sparsify", "-s", "[1, 2]")]
    public async Task Run_NestedValues_MatchMlr(params string[] verb)
    {
        string[] arguments = ["--icsv", "--ojsonl", "put", "-q", Expression, "then", .. verb];

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a,b,c,d,e\n0x1F,+31,1.,.5,-0\n", arguments)).ExitCode);
    }

    /// <summary>Deep enough to pass the widest indentation of a grouping key; mlr's time grows with the cube of the depth.</summary>
    [TestMethod]
    [DataRow("uniq", "-g", "a")]
    [DataRow("sort", "-f", "a")]
    [DataRow("stats1", "-a", "mode,maxlen", "-f", "a")]
    [DataRow("nest", "--ivar", ";", "-f", "a")]
    [DataRow("join", "--np", "--ul", "-j", "a", "-f", "sparse.jsonl")]
    [DataRow("group-by", "a")]
    [DataRow("decimate", "-n", "2", "-g", "a")]
    [DataRow("gap", "-g", "a")]
    [DataRow("grep", "a=")]
    [DataRow("grep", "-v", "-a", " {400}")]
    [DataRow("--seed", "1", "sample", "-k", "1", "-g", "a")]
    [DataRow("describe")]
    [DataRow("count-similar", "-g", "a")]
    [DataRow("fraction", "-f", "x", "-g", "a")]
    [DataRow("rank", "--sorted", "-f", "a")]
    [DataRow("rank", "-f", "a", "-g", "a")]
    [DataRow("most-frequent", "-f", "a")]
    [DataRow("least-frequent", "-f", "a")]
    [DataRow("sparsify")]
    [DataRow("put", "$b=1", "then", "altkv")]
    public async Task Run_ArraysNested200Deep_MatchMlr(params string[] verb)
    {
        string deep = "{\"a\":" + new string('[', 200) + new string(']', 200) + "}\n";
        string deeper = "{\"a\":" + new string('[', 201) + new string(']', 201) + "}\n";

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, deep + deeper + deep, ["--ijson", "--ojsonl", .. verb])).ExitCode);
    }

    [TestMethod]
    [DataRow("fraction", "-f", "a")]
    [DataRow("surv", "-d", "a", "-s", "a")]
    public async Task Run_ArraysNested200DeepAsNumbers_StopAsMlrDoes(params string[] verb)
    {
        string deep = "{\"a\":" + new string('[', 200) + new string(']', 200) + "}\n";

        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, deep, ["--ijson", "--ojsonl", .. verb])).ExitCode);
    }
}
