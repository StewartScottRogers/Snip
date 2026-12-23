using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// A <c>?//</c> alternative gives way to the next one on an error raised anywhere after the binding, not only in the
/// body, wherever its outputs go; the outputs are measured from the pinned jq-1.8.2 binary (<c>jq -c PROGRAM</c>).
/// </summary>
[TestClass]
public sealed class JqAlternativeRecoveryTests
{
    [TestMethod]
    [DataRow("(. as [$a] ?// $a | $a) | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow("(. as [$a] ?// $a | $a) as $x | if $x == 1 then error(\"x\") else $x end", "[1]")]
    [DataRow("(. as [$a] ?// $a | $a), 9 | if . == 1 then error(\"x\") else . end", "[1]\n9")]
    [DataRow("def f(g): g | if . == 1 then error(\"x\") else . end; f(. as [$a] ?// $a | $a)", "[1]")]
    [DataRow("def f($g): if $g == 1 then error(\"x\") else $g end; f(. as [$a] ?// $a | $a)", "[1]")]
    [DataRow("if (. as [$a] ?// $a | $a) == 1 then error(\"x\") else \"e\" end", "\"e\"")]
    [DataRow("error(. as [$a] ?// $a | $a)", " (not a string): [1]")]
    [DataRow(". as [$a] ?// $a | error(\"e\")", ": e")]
    [DataRow("last(. as [$a] ?// $a | $a) | error(\"x\")", ": x")]
    [DataRow("[(1,2) as $x | (. as [$a] ?// $a | $a) | if . == 1 then error(\"x\") else [$x, .] end]", "[[1,[1]],[2,[1]]]")]
    public void Alternative_ErrorDownstreamOfItsOutput_GivesTheNextOne(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, "[1]"));
    }

    [TestMethod]
    [DataRow("try ((. as [$a] ?// $a | $a) | error) catch .", "[1]")]
    [DataRow("(try (. as [$a] ?// $a | $a) catch \"c\") | error", " (not a string): [1]")]
    [DataRow("try (. as [$a] ?// $a | $a) catch \"c\" | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow("label $f | (. as [$a] ?// $a | $a) | ., break $f", "1\n[1]")]
    [DataRow("first(. as [$a] ?// $a | $a)", "1\n[1]")]
    [DataRow("try (label $f | (. as [$a] ?// $a | $a) | break $f) catch .", "")]
    [DataRow("(label $f | (try break $f catch .), 2) | error", " (not a string): {\"__jq\":0}")]
    public void TryAndLabel_ErrorDownstreamOfTheirOutput_PassesThemAndReachesTheAlternative(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, "[1]"));
    }

    [TestMethod]
    [DataRow("{a: (. as [$a] ?// $a | $a)} | if .a == 1 then error(\"x\") else . end", "{\"a\":[1]}")]
    [DataRow("{(. as [$a] ?// $a | $a | if . == 1 then . else \"k\" end): 2}", "{\"k\":2}")]
    [DataRow("\"\\(. as [$a] ?// $a | $a)\" | if . == \"1\" then error(\"x\") else . end", "\"[1]\"")]
    [DataRow("(. as [$a] ?// $a | $a) + [2]", "[1,2]")]
    [DataRow("[2] + (. as [$a] ?// $a | $a)", "[2,1]")]
    [DataRow("(. as [$a] ?// $a | $a) + (. as [$a] ?// $a | $a) | if type == \"number\" then error(\"x\") else . end", "[1,1]")]
    [DataRow("-(. as [$a] ?// [[$a]] ?// $a | $a | if type == \"number\" then \"s\" else 3 end)", "-3")]
    [DataRow("((. as [$a] ?// $a | $a) and true) | error", " (not a string): true")]
    [DataRow("(true and (. as [$a] ?// $a | $a)) | error", " (not a string): true")]
    [DataRow("((. as [$a] ?// $a | $a) // 3) | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow("(null // (. as [$a] ?// $a | $a)) | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow("range(0; . as [$a] ?// $a | $a | if . == 1 then 2 else 3 end) | if . == 1 then error(\"x\") else . end", "0\n0\n: x")]
    [DataRow("getpath(. as [$a] ?// $a | $a | if . == 1 then [0] else [] end) | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow(".[(. as [$a] ?// $a | $a | if . == 1 then \"a\" else 0 end)]", "1")]
    [DataRow(".[(. as [$a] ?// $a | $a | if . == 1 then \"a\" else 0 end):]", "[1]")]
    [DataRow("(. as [$a] ?// $a | $a) | .[]", "1")]
    public void Alternative_ErrorAfterItsOutputWasUsedInAnotherNode_GivesTheNextOne(string program, string expected)
    {
        Assert.AreEqual(expected, CoreProgramRunner.Run(program, "[1]"));
    }

    [TestMethod]
    [DataRow("reduce (. as [$a] ?// $a | $a) as $x (0; if $x == 1 then error(\"x\") else [., $x] end)", "[null,[1]]")]
    [DataRow("reduce (. as [$a] ?// $a | $a) as $x (0; if $x == 1 then (5, error(\"x\")) else [., $x] end)", "[5,[1]]")]
    [DataRow("reduce . as [$a] ?// $a (0; if $a == 1 then error(\"x\") else [., $a] end)", "[null,[1]]")]
    [DataRow("reduce 1 as $x ((. as [$a] ?// $a | $a); .) | if . == 1 then error(\"x\") else . end", "[1]")]
    [DataRow("reduce (1, 2) as $x (0; if $x == 1 then empty else [., $x] end)", "[null,2]")]
    [DataRow("[foreach (1, 2) as $x (0; if $x == 1 then empty else [., $x] end)]", "[[null,2]]")]
    [DataRow("foreach (. as [$a] ?// $a | $a) as $x (0; if $x == 1 then error(\"x\") else [., $x] end)", "[null,[1]]")]
    [DataRow("foreach . as [$a] ?// $a (0; [., $a]; if $a == 1 then error(\"x\") else . end)", "[[0,1],[1]]")]
    [DataRow("foreach . as [$a] ?// $a (0; [., $a]) | if .[1] == 1 then error(\"x\") else . end", "[[0,1],[1]]")]
    public void ReduceAndForeach_UpdateWithoutOutputOrRecoveredError_GoOnFromNullOrTheLastState(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, "[1]"));
    }

    [TestMethod]
    [DataRow(". as {((\"a\", 1)): $x} ?// $x | $x", "{\"a\":1}", "1\n{\"a\":1}")]
    [DataRow("reduce . as {((\"a\", 1)): $x} ?// $x (0; [., $x])", "{\"a\":1}", "[[0,1],{\"a\":1}]")]
    [DataRow(". as {(. as {a: $k} ?// $k | if $k == 1 then \"a\" else \"b\" end): $x} | if $x == 1 then error(\"x\") else $x end", "{\"a\":1,\"b\":2}", "2")]
    [DataRow(". as [[$a, $b]] ?// [$a] ?// $a | [$a, $b] | if .[1] == 2 then error(\"x\") else . end", "[[1,2]]", "[[1,2],null]")]
    public void Alternative_PatternPartsAndKeys_AreRetriedInTurn(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow(".a.b?", "\"x\"", ": Cannot index string with string (\"a\")")]
    [DataRow(".a[]?", "\"x\"", ": Cannot index string with string (\"a\")")]
    [DataRow(".a[1:]?", "\"x\"", ": Cannot index string with string (\"a\")")]
    [DataRow(".[error(\"x\")]?", "null", ": x")]
    [DataRow(".[error(\"x\"):]?", "null", ": x")]
    [DataRow(".[1:error(\"x\")]?", "null", ": x")]
    [DataRow("(.a?).b?", "\"x\"", "")]
    [DataRow("[.[].a?]", "[1,\"x\",{\"a\":3}]", "[3]")]
    [DataRow("[.[][]?]", "[1,\"x\",[3],{\"a\":4}]", "[3,4]")]
    [DataRow("[.[][0:1]?]", "[1,\"x\",[3]]", "[\"x\",[3]]")]
    public void OptionalAccess_DropsOnlyTheErrorOfReachingIn(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }
}
