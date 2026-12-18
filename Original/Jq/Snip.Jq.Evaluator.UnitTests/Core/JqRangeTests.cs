namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// The bytecoded builtin <c>range(start; end)</c>, measured from jq-1.8.2: start varies slowest, and the count runs
/// lazily (<c>range(0; infinite)</c> under <c>limit</c>).
/// </summary>
[TestClass]
public sealed class JqRangeTests
{
    [TestMethod]
    [DataRow("[range(0;3)]", "[0,1,2]")]
    [DataRow("[range(1,2;3,4)]", "[1,2,1,2,3,2,2,3]")]
    [DataRow("[range(0.5;3)]", "[0.5,1.5,2.5]")]
    [DataRow("[range(3;1)]", "[]")]
    [DataRow("[range(0;2.5)]", "[0,1,2]")]
    [DataRow("[range(-1;1)]", "[-1,0]")]
    [DataRow("1 as $x | [range($x;3)]", "[1,2]")]
    [DataRow("[label $out | range(0;infinite) | if . == 3 then break $out else . end]", "[0,1,2]")]
    [DataRow("[label $out | range(0;nan) | if . == 2 then break $out else . end]", "[0,1]")]
    [DataRow("range(\"a\";2)", ": Range bounds must be numeric")]
    [DataRow("range(0;\"b\")", ": Range bounds must be numeric")]
    [DataRow("range(null;2)", ": Range bounds must be numeric")]
    [DataRow("[1,2] | path(range(0;1))", ": Invalid path expression with result 0")]
    public void Count_Bounds_MatchJq(string program, string expected)
    {
        string actual = CoreProgramRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }
}
