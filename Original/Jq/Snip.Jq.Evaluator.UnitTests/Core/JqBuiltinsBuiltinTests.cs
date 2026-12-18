namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>builtins</c>: jq-1.8.2 outputs one array of 226 <c>name/arity</c> strings, from
/// <c>have_literal_numbers/0</c> to <c>builtins/0</c>, with <c>acos/0</c> at index 116 and <c>first/0</c> at 200.
/// </summary>
[TestClass]
public sealed class JqBuiltinsBuiltinTests
{
    [TestMethod]
    public void Invoke_AnyInput_GivesJqsList()
    {
        string actual = CoreProgramRunner.Run("[builtins] | length, (builtins | length, .[0], .[-1], .[116], .[200])");

        Assert.AreEqual("1\n226\n\"have_literal_numbers/0\"\n\"builtins/0\"\n\"acos/0\"\n\"first/0\"", actual);
    }
}
