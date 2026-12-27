using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// <c>+</c> on arrays and objects, and <c>*</c> on objects, leave their operands as they were, at the lengths where the
/// result shares with the left side. Each expected output was measured from the pinned jq-1.8.2 binary.
/// </summary>
[TestClass]
public sealed class JqAdditionTests
{
    private const string Numbers = "def numbers: [range(40)]; ";
    private const string Members = "def members: reduce range(40) as $i ({}; . + {(\"k\\($i)\"): $i}); ";

    [TestMethod]
    [DataRow(
        Numbers + "numbers as $a | ($a + [1]) as $b | ($b + [2]) as $c | ($b + [3]) as $d | [$a, $b, $c, $d | [length, .[40], .[41]]]",
        "[[40,null,null],[41,1,null],[42,1,2],[42,1,3]]")]
    [DataRow(
        Members + "members as $o | ($o + {x: 1}) as $p | ($p + {x: 2, k0: 9}) as $q | [$o, $p, $q | [length, .x, .k0]]",
        "[[40,null,0],[41,1,0],[41,2,9]]")]
    [DataRow(Numbers + "numbers | [., . + [1], .] | map(length)", "[40,41,40]")]
    [DataRow(Members + "members | [(., . + {k1: 9}, .) | .k1]", "[1,9,1]")]
    [DataRow(Numbers + "[foreach range(3) as $i (numbers; . + [$i]; .)] | map([length, .[-1]])", "[[41,0],[42,1],[43,2]]")]
    [DataRow(Numbers + "[reduce (1, 2) as $i (numbers; . + [$i], . + [-$i]) | [length, .[-1]]]", "[[42,-2]]")]
    [DataRow(
        Members + "members as $o | ($o * {x: 1}) as $p | ($p * {x: 2, k0: 9}) as $q | [$o, $p, $q | [length, .x, .k0, keys_unsorted[-1]]]",
        "[[40,null,0,\"k39\"],[41,1,0,\"x\"],[41,2,9,\"x\"]]")]
    public void AdditionAndMerge_LeaveTheLeftSideUnchangedWhereTheProgramStillRefersToIt(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, catalogue: CoreProgramRunner.Catalogue(new FakeProcessHost())));
    }
}
