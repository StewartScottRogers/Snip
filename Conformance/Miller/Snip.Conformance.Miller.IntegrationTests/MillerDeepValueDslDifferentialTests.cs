namespace Snip.Conformance.Miller;

/// <summary>Compares the DSL's functions, comparisons and <c>print</c> on deeply nested values with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerDeepValueDslDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("depth($a)")]
    [DataRow("leafcount($a)")]
    [DataRow("json_stringify(flatten($a, \".\"))")]
    [DataRow("json_stringify(unflatten(flatten({\"b\": $a}, \".\"), \".\"))")]
    [DataRow("json_stringify(arrayify($a))")]
    [DataRow("json_stringify($a)")]
    [DataRow("json_stringify(json_parse(json_stringify($a)))")]
    [DataRow("json_stringify(fmtnum($a, \"%d\"))")]
    [DataRow("json_stringify(fmtifnum($a, \"%d\"))")]
    [DataRow("$a == $a")]
    [DataRow("$a != [$a]")]
    [DataRow("{\"b\": $a} == {\"b\": $a}")]
    public Task Run_ArraysNested5000Deep_MatchMlr(string expression) => this.AssertMatchesAsync(5_000, expression);

    /// <summary>
    /// The functions that take a value's multi-line text go less deep, since mlr's time for it grows with the cube of the
    /// depth: <c>string</c> of 5,000 nested arrays took it 391 seconds. Past 64 levels snip groups by a shorter text.
    /// </summary>
    [TestMethod]
    [DataRow("$a")]
    [DataRow("string($a)")]
    [DataRow("json_stringify($a, true)")]
    [DataRow("splitax($a, \",\")")]
    [DataRow("distinct_count([$a, [$a], $a])")]
    [DataRow("mode([1, $a, $a])")]
    [DataRow("antimode([$a, 1, $a])")]
    [DataRow("[minlen([$a]), maxlen([$a, 1])]")]
    [DataRow("percentiles([1, 2], [$a])")]
    [DataRow("sort([[$a], $a, 1], \"c\")")]
    [DataRow("sort([[$a], $a, 1], \"t\")")]
    [DataRow("$a =~ \"\\[7\\]\"")]
    [DataRow("any([$a], func(e) {return e})")]
    [DataRow("sort([1, 2], func(b, c) {return $a})")]
    public Task Run_TextOfArraysNested200Deep_MatchesMlr(string expression) => this.AssertMatchesAsync(200, expression);

    /// <summary>mlr's time for <c>min</c> and <c>max</c> doubles with each level.</summary>
    [TestMethod]
    [DataRow("min($a)")]
    [DataRow("max($a, 3)")]
    public Task Run_ExtremumOfArraysNested10Deep_MatchesMlr(string expression) => this.AssertMatchesAsync(10, expression);

    /// <summary>A number is written in a map or an array as JSON writes its value, and bytes as a string, whichever function takes the text.</summary>
    [TestMethod]
    [DataRow("string($z)")]
    [DataRow("mode([$z])")]
    [DataRow("minlen([$z])")]
    [DataRow("$z =~ \"\\\"h\\\": 31,\"")]
    [DataRow("$z =~ \"\\\"616263\\\"\"")]
    [DataRow("any([$z], func(e) {return e})")]
    [DataRow("sort([[0x1F], [30], [31]], \"c\")")]
    public Task Run_TextOfNumbersAndBytesInMap_MatchesMlr(string expression) => MillerComparer.AssertMatchesWithInputAsync(
        TestContext,
        "a,b,c,d,e\n0x1F,+31,1.,.5,-0\n",
        "--icsv",
        "--ojson",
        "put",
        "-q",
        "$z = {\"h\": $a, \"p\": $b, \"d\": $c, \"x\": $d, \"m\": $e, \"s\": \"\\b\\f\\n\\r\\t\\\"\", \"b\": bytes(\"abc\"), \"n\": [$a, [$c]], \"o\": {}, \"l\": []}; print " + expression);

    private Task AssertMatchesAsync(int levels, string expression) => MillerComparer.AssertMatchesWithInputAsync(
        TestContext, "{\"a\":" + new string('[', levels) + "7" + new string(']', levels) + "}\n", "--ijson", "--ojson", "put", "-q", "print " + expression);
}
