using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// How deep jq-1.8.2 goes into values and along paths before it raises an error, measured with the pinned binary, and
/// that snip gives the same answer on a thread with .NET's default stack size. <c>d(n)</c> is <c>0</c> inside n arrays,
/// <c>o(n)</c> inside n objects, and <c>p(n; l)</c> is l inside n arrays.
/// </summary>
[TestClass]
public sealed class JqValueOrderDepthTests
{
    private const string Definitions = "def d(n): reduce range(n) as $i (0; [.]); def o(n): reduce range(n) as $i (0; {a: .}); "
        + "def p(n; l): reduce range(n) as $i (l; [.]); def w(n): p(0; {}) | reduce range(n) as $i (.; {a: .}); ";

    [TestMethod]
    [DataRow("d(10000) as $a | d(10000) as $b | $a == $b, $a != $b, $a < $b", "true\nfalse\nfalse")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a == $b", ": Equality check too deep")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a != $b", ": Equality check too deep")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a < $b", ": Comparison too deep")]
    [DataRow("d(10001) as $a | $a <= $a", ": Comparison too deep")]
    [DataRow("d(10000) as $a | d(10000) as $b | [$a, $b] | (sort | length), (unique | length)", "2\n1")]
    [DataRow("d(10001) as $a | d(10001) as $b | [$a, $b] | sort", ": Comparison too deep")]
    [DataRow("d(10001) as $a | d(10001) as $b | [$a, $b] | unique", ": Comparison too deep")]
    [DataRow("d(10001) as $a | [$a] | (sort | length), (unique | length)", "1\n1")]
    [DataRow("d(10000) as $a | d(10000) as $b | $a | contains($b)", "true")]
    [DataRow("d(10001) as $a | $a | contains($a)", ": Containment check too deep")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a - $b, ($a | index($b))", "[]\n0")]
    [DataRow("d(10002) as $a | d(10002) as $b | $a - $b", ": Equality check too deep")]
    [DataRow("d(10002) as $a | d(10002) as $b | $a | index($b)", ": Equality check too deep")]
    [DataRow("o(10000) as $a | o(10000) as $b | $a == $b, ($a | contains($b))", "true\ntrue")]
    [DataRow("o(10000) as $a | o(10000) as $b | $a < $b", ": Comparison too deep")]
    [DataRow("o(9999) as $a | o(9999) as $b | $a < $b", "false")]
    [DataRow("w(10000) < w(10000)", ": Comparison too deep")]
    [DataRow("w(9999) < w(9999)", "false")]
    [DataRow("o(10001) as $a | o(10001) as $b | $a == $b", ": Equality check too deep")]
    [DataRow("o(10001) as $a | o(10001) as $b | $a | contains($b)", ": Containment check too deep")]
    public void DeepValues_AnswerAsFarAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DefaultStackRunner.Run(Definitions + program));
    }

    [TestMethod]
    public void Ordering_EqualNullsAndBooleans_SortNeitherFirst()
    {
        Assert.AreEqual("false\ntrue", DefaultStackRunner.Run("null < null, [null, true] <= [null, true]"));
    }

    [TestMethod]
    [DataRow("==", "\"Equality check too deep\"")]
    [DataRow("!=", "\"Equality check too deep\"")]
    [DataRow("<", "\"Comparison too deep\"")]
    public void TryCatch_ArraysAMillionDeep_GivesJqsError(string comparison, string expected)
    {
        string program = Definitions + "d(1000000) as $a | d(1000000) as $b | try ($a " + comparison + " $b) catch .";

        Assert.AreEqual(expected, DefaultStackRunner.Run(program));
    }

    [TestMethod]
    [DataRow("d(10001) as $a | $a == $a, [$a] == [$a]", "true\ntrue")]
    [DataRow("d(10001) as $a | d(5) as $b | $a == $b", "false")]
    [DataRow("[d(10001), 1] == [d(10001)]", "false")]
    [DataRow("p(10001; 1) == p(10001; \"x\")", ": Equality check too deep")]
    [DataRow("{y: 1, x: d(10001)} == {y: 2, x: d(10001)}", "false")]
    [DataRow("{x: d(10001)} == {y: d(10001)}", "false")]
    [DataRow("{x: d(10001)} == {x: d(10001), z: 1}", ": Equality check too deep")]
    [DataRow("[nan] as $a | $a == $a, [nan] == [nan], nan == nan", "true\nfalse\nfalse")]
    [DataRow("{a: 1} == {a: 1, b: 2}, [1] == [1, 2], {a: [true, null, \"s\"]} == {a: [true, null, \"s\"]}", "false\nfalse\ntrue")]
    public void Equality_LooksNoFurtherThanJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DefaultStackRunner.Run(Definitions + program));
    }

    [TestMethod]
    [DataRow("{y: 1, x: d(10001)} as $a | {x: d(10001)} | contains($a)", "false")]
    [DataRow("d(10001) as $a | [$a, 1] | contains([1])", "true")]
    [DataRow("d(10001) as $a | [1, $a] | contains([$a, 2])", ": Containment check too deep")]
    [DataRow("p(10001; true) | contains(p(10001; false))", ": Containment check too deep")]
    [DataRow("{a: [1, 2]} | contains({a: [2]}), contains({a: [3]}), contains({b: 1})", "true\nfalse\nfalse")]
    public void Containment_StopsAtTheFirstAnswerThatSettlesIt(string program, string expected)
    {
        Assert.AreEqual(expected, DefaultStackRunner.Run(Definitions + program));
    }

    [TestMethod]
    [DataRow("w(10000) * w(10000) | type", ": Object merge too deep")]
    [DataRow("w(9999) * w(9999) | type", "\"object\"")]
    [DataRow("o(10001) * o(10001) | type", "\"object\"")]
    [DataRow("try (o(10002) * o(10002)) catch .", "\"Object merge too deep\"")]
    [DataRow("o(20000) * {} | type", "\"object\"")]
    [DataRow("{a: {b: 1}, c: 2} * {a: {d: 3}, e: {f: 4}}", "{\"a\":{\"b\":1,\"d\":3},\"c\":2,\"e\":{\"f\":4}}")]
    public void Merge_GoesAsFarAsJqDoes(string program, string expected)
    {
        // w(n) is {} inside n objects, so it has one more object than o(n).
        string shifted = program.Replace("w(10000)", "w(10001)", StringComparison.Ordinal).Replace("w(9999)", "w(10000)", StringComparison.Ordinal);

        Assert.AreEqual(expected, DefaultStackRunner.Run(Definitions + shifted));
    }

    [TestMethod]
    [DataRow("d(10000) | (.. | numbers) = 1 | type", "\"array\"")]
    [DataRow("d(10001) | (.. | numbers) = 1 | type", ": Path too deep")]
    [DataRow("d(9999) | (.. | numbers) |= 1 | type", "\"array\"")]
    [DataRow("d(10000) | (.. | numbers) |= 1 | type", ": Path too deep")]
    [DataRow("d(10000) | (.. | numbers) += 1 | type", ": Path too deep")]
    [DataRow("d(10000) | (.. | numbers) |= empty | type", "\"array\"")]
    [DataRow("d(10001) | (.. | numbers) |= empty | type", ": Path too deep")]
    [DataRow("try getpath([range(10001) | 0]) catch .", "\"Path too deep\"")]
    public void PathEditing_FollowsPathsAsLongAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DefaultStackRunner.Run(Definitions + program));
    }

    [TestMethod]
    public void SetPathAndDeletePaths_PathOfTenThousandAndOneKeys_RaisePathTooDeep()
    {
        JqArray path = new(Enumerable.Repeat<JqValue>(new JqString("a"), JqDepthLimit.Maximum + 1));

        JqError set = Assert.ThrowsExactly<JqError>(() => JqPathEditing.SetPath(JqValue.Null, path, JqValue.True));
        JqError delete = Assert.ThrowsExactly<JqError>(() => JqPathEditing.DeletePaths(JqValue.Null, new JqArray([path])));

        Assert.AreEqual("Path too deep", set.Message);
        Assert.AreEqual("Path too deep", delete.Message);
    }
}
