using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>Numbers with more digits than a double holds compare as jq-1.8.2 compares them, measured with the pinned binary.</summary>
[TestClass]
public sealed class JqNumberComparisonTests
{
    [TestMethod]
    [DataRow("[9007199254740993 == 9007199254740992, 9007199254740993 != 9007199254740992]", "[false,true]")]
    [DataRow(
        "[9007199254740993 < 9007199254740992, 9007199254740992 < 9007199254740993, 9007199254740993 > 9007199254740992, "
        + "9007199254740993 <= 9007199254740992, 9007199254740992 >= 9007199254740993]",
        "[false,true,true,false,false]")]
    [DataRow("[-9007199254740993 < -9007199254740992, -9007199254740992 < -9007199254740993]", "[true,false]")]
    [DataRow("[123456789012345678901234567890 < 123456789012345678901234567891, 0.10000000000000000000001 > 0.1, -0.10000000000000000000001 < -0.1]", "[true,true,true]")]
    [DataRow("[1e1000 == 1e1001, 1e1000 < 1e1001, -1e1000 < -1e1001]", "[false,true,false]")]
    [DataRow("[1e-1000 == 0, 1e-1000 > 0, -1e-1000 < 0, 0 < 1e-1000]", "[false,true,true,true]")]
    [DataRow("[-0 == 0, 0.000 == 0, 1.0 == 1.00, 100 == 1e2, 1.5 < 15e-1, 1.5 == 15e-1]", "[true,true,true,true,false,true]")]
    [DataRow("[9007199254740993 == (9007199254740992 + 0), (9007199254740993 + 0) == 9007199254740992]", "[true,true]")]
    [DataRow("[9007199254740993 < (9007199254740992 + 0), (9007199254740992 + 0) < 9007199254740993]", "[false,false]")]
    [DataRow("[{a: 9007199254740993} == {a: 9007199254740992}, [[9007199254740993]] == [[9007199254740992]]]", "[false,false]")]
    [DataRow("9007199254740993 as $x | $x == $x", "true")]
    [DataRow("[9007199254740992, 9007199254740993] - [9007199254740993]", "[9007199254740992]")]
    public void LargeLiterals_CompareAsExactDecimals(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("[9007199254740993, 9007199254740992] | sort", "[9007199254740992,9007199254740993]")]
    [DataRow("[9007199254740993, 9007199254740992, 9007199254740993] | unique", "[9007199254740992,9007199254740993]")]
    [DataRow("[9007199254740993, 9007199254740992, 9007199254740993] | group_by(.)", "[[9007199254740992],[9007199254740993,9007199254740993]]")]
    [DataRow("[9007199254740993, 9007199254740992] | min, max", "9007199254740992\n9007199254740993")]
    [DataRow("[9007199254740992, 9007199254740993] | index(9007199254740993), indices(9007199254740993), rindex(9007199254740992)", "1\n[1]\n0")]
    [DataRow("[9007199254740992] | contains([9007199254740993])", "false")]
    public void BuiltinsOverLargeLiterals_TellThemApart(string program, string expected)
    {
        Assert.AreEqual(expected, CoreProgramRunner.Run(program));
    }
}
