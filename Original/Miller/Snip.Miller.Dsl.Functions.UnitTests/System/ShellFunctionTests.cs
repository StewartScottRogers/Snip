namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class ShellFunctionTests
{
    [TestMethod]
    public void System_String_RunsItThroughTheShellAndTrimsTrailingNewlines()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "a\nb\n\n";

        MillerValue result = calls.Call("system", MillerValue.FromString("echo a; echo b"));

        Assert.AreEqual("echo a; echo b", calls.Runner.LastCommandLine);
        Assert.AreEqual(MillerValueKind.String, result.Kind);
        Assert.AreEqual("a\nb", result.OutputText);
    }

    [TestMethod]
    public void System_EmptyCommandWithNoOutput_GivesEmpty()
    {
        SystemCalls calls = new();
        calls.Runner.Output = string.Empty;

        MillerValue result = calls.Call("system", MillerValue.Empty);

        Assert.AreEqual(string.Empty, calls.Runner.LastCommandLine);
        Assert.AreSame(MillerValue.Empty, result);
    }

    [TestMethod]
    public void System_CommandFails_GivesError()
    {
        SystemCalls calls = new();

        Assert.AreSame(MillerValue.Error, calls.Call("system", MillerValue.FromString("exit 1")));
    }

    [TestMethod]
    public void System_NotAString_GivesErrorWithoutRunningAnything()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "ran";
        MillerValue[] notStrings =
        [
            MillerValue.Absent, MillerValue.Error, MillerValue.True, MillerValue.FromInt(1),
            MillerValue.FromMap(new MillerMap()), MillerValue.FromArray([MillerValue.FromInt(1)]),
        ];

        foreach (MillerValue value in notStrings)
        {
            Assert.AreSame(MillerValue.Error, calls.Call("system", value), value.TypeName);
        }

        Assert.IsNull(calls.Runner.LastCommandLine);
    }
}
