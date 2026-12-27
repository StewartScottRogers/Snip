using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Paths;

/// <summary>
/// An update never changes a value the program still refers to: through a variable, a later output of the same input,
/// <c>try</c>, <c>?</c>, <c>reduce</c> or <c>foreach</c>. The arrays and objects are long enough for a changed copy to
/// share what did not change. The outputs are those measured from the pinned jq-1.8.2 binary.
/// </summary>
public sealed partial class JqPathEvaluatorTests
{
    private const string LongObject = "reduce range(40) as $i ({}; .[\"k\\($i)\"] = $i) | . as $a | ";

    [TestMethod]
    [DataRow("[range(40)] | . as $a | .[] |= 0 | [($a|add), add]", "[780,0]")]
    [DataRow("[range(40)] | . as $a | .[] += 1 | [($a|add), add]", "[780,820]")]
    [DataRow("[range(40)] | (.[0] = -1) as $b | [($b|.[0,1]), (.[0,1]), ($b | .[1] = -2 | .[0,1]), ($b|.[0,1])]", "[-1,1,0,1,-1,-2,-1,1]")]
    [DataRow("[range(40)] | .[0] = 100 | [(.[1] = (7,8)) | .[0,1]]", "[100,7,100,8]")]
    [DataRow("[range(40)] | .[0] = 100 | [try (.[1] = 9 | error(\"x\")) catch ., .[0,1]]", "[\"x\",100,1]")]
    [DataRow("[range(40)] | .[0] = 100 | . as $a | [.[] |= (if . == 3 then error(\"x\") else 0 end)]? // [$a[0,1,3]]", "[100,1,3]")]
    [DataRow("[reduce range(50) as $i ([]; .[$i] = $i) | . as $a | reduce range(50) as $i (.; .[$i] += 1) | ($a|add), add]", "[1225,1275]")]
    [DataRow("[foreach range(40) as $i ([]; .[$i] = $i; if $i > 35 then . else empty end)] | map(length)", "[37,38,39,40]")]
    [DataRow("[reduce range(36) as $i ([]; .[$i] = $i) | (.[0] = \"a\", .[0] = \"b\", .) | .[0]]", "[\"a\",\"b\",0]")]
    [DataRow("reduce range(40) as $i ([]; .[$i] = [$i]) | . as $a | .[][] |= . + 1 | [($a|add|add), (add|add)]", "[780,820]")]
    [DataRow(LongObject + ".[] |= 0 | [($a|add), add, (keys_unsorted|.[0,39])]", "[780,0,\"k0\",\"k39\"]")]
    [DataRow(LongObject + "[(.k1 = (5,6) | .k1, .k2), .k1, $a.k1, ($a | .new = 1 | length), ($a|length)]", "[5,2,6,2,1,1,41,40]")]
    public void Update_LeavesEveryValueStillReferredToAsItWas(string program, string expected)
    {
        Assert.AreEqual(expected, CoreProgramRunner.Run(program));
    }
}
