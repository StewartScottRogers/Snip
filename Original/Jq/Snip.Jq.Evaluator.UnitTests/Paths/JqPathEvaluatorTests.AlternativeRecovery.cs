using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Paths;

/// <summary>
/// A <c>?//</c> alternative in path mode and in an assignment gives way to the next one on an error raised anywhere
/// after the binding, with the outputs and error text measured from the pinned jq-1.8.2 binary.
/// </summary>
public sealed partial class JqPathEvaluatorTests
{
    [TestMethod]
    [DataRow("path(. as [$a] ?// $a | .)", "[1]", "[]")]
    [DataRow("path(. as [$a] ?// $a | $a)", "[1]", "[0]")]
    [DataRow("path(. as [$a] ?// {a: $a} ?// $a | .)", "[1]", "[]")]
    [DataRow("path((. as [$a] ?// $a | $a) and true)", "[1]", ": Invalid path expression with result true")]
    [DataRow("path((. as [$a] ?// $a | $a) // .)", "[1]", "[0]")]
    [DataRow("path(null // (. as [$a] ?// $a | .))", "[1]", "[]")]
    [DataRow("path(getpath(. as [$a] ?// $a | $a | if . == 1 then [0] else [] end)) | if . == [0] then error(\"x\") else . end", "[1]", "[]")]
    [DataRow("path(getpath(. as [$a] ?// $a | $a))", "[1]", "[1]")]
    [DataRow("path(reduce . as [$a] ?// $a (.; if $a == 1 then error(\"x\") else . end))", "[1]", ": Invalid path expression with result null")]
    [DataRow("path(foreach . as [$a] ?// $a (.; .))", "[1]", "[]")]
    [DataRow("path(foreach . as [$a] ?// $a (.; .; .))", "[1]", "[]")]
    [DataRow("path(foreach (0, 1) as $x (.; if $x == 0 then empty else . end))", "[1,2]", ": Invalid path expression with result null")]
    public void EvaluatePath_AlternativeBeforeAnError_MatchesJq(string program, string input, string expected)
    {
        string actual = JqProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("(. as [$a] ?// $a | $a) = 3", "[1]", "[3]")]
    [DataRow("(. as [$a] ?// $a | .) = 5", "[1]", "5")]
    [DataRow(".[0] = (. as [$a] ?// $a | $a) | if . == [1] then error(\"x\") else . end", "[1]", "[[1]]")]
    [DataRow(".[0] += (. as [$a] ?// $a | $a | if . == 1 then \"s\" else 4 end)", "[1]", "[5]")]
    [DataRow(". |= (. as [$a] ?// $a | $a)", "[1]", ": Paths must be specified as an array")]
    [DataRow(". |= (. as [$a] ?// $a | if $a == 1 then 1 else empty end)", "[1]", "null")]
    [DataRow("path(. |= (. as [$a] ?// $a | $a))", "[1]", ": Invalid path expression near attempt to access element 0 of [[1]]")]
    [DataRow("path(. |= (. as [$a] ?// $a | if $a == 1 then 1 else empty end))", "[1]", ": Invalid path expression near attempt to access element 0 of [null,[[]]]")]
    [DataRow("(. as [$a] ?// $a | .[0]) |= (if . == 1 then error(\"x\") else 7 end)", "[1]", ": x")]
    [DataRow(".[-5] |= 3", "[1]", ": Out of bounds negative array index")]
    [DataRow("(.[] |= 1) | [label $f | try break $f catch .]", "{\"a\":0,\"b\":1}", "[{\"__jq\":2}]")]
    [DataRow("(.a = 1) | [label $f | try break $f catch .]", "{\"a\":0,\"b\":1}", "[{\"__jq\":0}]")]
    public void EvaluateAssignment_AlternativeBeforeAnError_MatchesJq(string program, string input, string expected)
    {
        string actual = JqProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
