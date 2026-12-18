namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>leaf_paths</c>, which jq-1.8.2 no longer defines. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqLeafPathsTests
{
    [TestMethod]
    [DataRow("leaf_paths", "{}", "jq: error: leaf_paths/0 is not defined at <top-level>, line 1, column 1:\n    leaf_paths\n    ^^^^^^^^^^\njq: 1 compile error\n")]
    [DataRow("[leaf_paths]", "{}", "jq: error: leaf_paths/0 is not defined at <top-level>, line 1, column 2:\n    [leaf_paths]\n     ^^^^^^^^^^\njq: 1 compile error\n")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
