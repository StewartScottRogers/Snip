namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print exec(...)}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class ExecFunctionTests
{
    [TestMethod]
    public void Exec_ProgramOnly_RunsItWithNoArgumentsAndDefaultOptions()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "\n";

        MillerValue result = calls.Call("exec", MillerValue.FromString("echo"));

        MillerProgramRequest request = calls.Runner.LastRequest!;
        Assert.AreEqual("echo", request.Program);
        Assert.IsEmpty(request.Arguments);
        Assert.IsNull(request.Environment);
        Assert.IsNull(request.WorkingDirectory);
        Assert.IsNull(request.StandardInput);
        Assert.IsFalse(request.CombineOutput);
        Assert.AreSame(MillerValue.Empty, result);
    }

    [TestMethod]
    public void Exec_ArrayOfArguments_PassesEachAsTextAndTrimsTrailingNewlines()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "1 2.5 a\n";

        MillerValue result = calls.Call(
            "exec",
            MillerValue.FromString("echo"),
            MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromFloat(2.5), MillerValue.FromString("a")]));

        CollectionAssert.AreEqual(new[] { "1", "2.5", "a" }, calls.Runner.LastRequest!.Arguments.ToArray());
        Assert.AreEqual("1 2.5 a", result.OutputText);
    }

    [TestMethod]
    public void Exec_SecondArgumentNotAnArray_PassesNoArguments()
    {
        SystemCalls calls = new();
        calls.Runner.Output = string.Empty;

        calls.Call("exec", MillerValue.FromString("echo"), MillerValue.FromString("x"));

        Assert.IsEmpty(calls.Runner.LastRequest!.Arguments);
    }

    [TestMethod]
    public void Exec_Options_SetEnvironmentDirectoryInputAndCombinedOutput()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "x";
        MillerMap options = new();
        options.Put("env", MillerValue.FromArray([MillerValue.FromString("X=5")]));
        options.Put("dir", MillerValue.FromString("Hosts"));
        options.Put("stdin_string", MillerValue.FromString("hello"));
        options.Put("combined_output", MillerValue.True);
        options.Put("other", MillerValue.FromMap(new MillerMap()));

        MillerValue result = calls.Call("exec", MillerValue.FromString("cmd"), MillerValue.FromArray([]), MillerValue.FromMap(options), MillerValue.FromInt(4));

        MillerProgramRequest request = calls.Runner.LastRequest!;
        CollectionAssert.AreEqual(new[] { "X=5" }, request.Environment!.ToArray());
        Assert.AreEqual("Hosts", request.WorkingDirectory);
        Assert.AreEqual("hello", request.StandardInput);
        Assert.IsTrue(request.CombineOutput);
        Assert.AreEqual("x", result.OutputText);
    }

    [TestMethod]
    public void Exec_EnvironmentNotAnArray_EmptiesTheEnvironment()
    {
        SystemCalls calls = new();
        calls.Runner.Output = "a";
        MillerMap options = new();
        options.Put("env", MillerValue.FromString("x"));
        options.Put("combined_output", MillerValue.False);

        calls.Call("exec", MillerValue.FromString("echo"), MillerValue.FromArray([MillerValue.FromString("a")]), MillerValue.FromMap(options));

        Assert.IsEmpty(calls.Runner.LastRequest!.Environment!);
        Assert.IsFalse(calls.Runner.LastRequest.CombineOutput);
    }

    [TestMethod]
    public void Exec_ProgramFails_GivesError()
    {
        SystemCalls calls = new();

        Assert.AreSame(MillerValue.Error, calls.Call("exec", MillerValue.FromString("nonexist_prog_zz")));
        Assert.IsNotNull(calls.Runner.LastRequest);
    }

    [TestMethod]
    public void Exec_NoArguments_GivesErrorWithoutRunningAnything()
    {
        SystemCalls calls = new();

        Assert.AreSame(MillerValue.Error, calls.Call("exec"));
        Assert.IsNull(calls.Runner.LastRequest);
    }

    [TestMethod]
    [DataRow("program array")]
    [DataRow("argument map")]
    [DataRow("options string")]
    [DataRow("env element array")]
    [DataRow("dir map")]
    [DataRow("stdin_string array")]
    [DataRow("combined_output string")]
    public void Exec_UnusableValue_GivesErrorWithoutRunningAnything(string where)
    {
        SystemCalls calls = new();
        calls.Runner.Output = "ran";
        MillerValue array = MillerValue.FromArray([MillerValue.FromString("echo")]);
        MillerValue map = MillerValue.FromMap(new MillerMap());
        MillerValue program = where == "program array" ? array : MillerValue.FromString("echo");
        MillerValue arguments = MillerValue.FromArray(where == "argument map" ? [map] : []);
        MillerValue options = where == "options string" ? MillerValue.FromString("x") : MillerValue.FromMap(OptionsFor(where, array, map));

        Assert.AreSame(MillerValue.Error, calls.Call("exec", program, arguments, options));
        Assert.IsNull(calls.Runner.LastRequest);
    }

    private static MillerMap OptionsFor(string where, MillerValue array, MillerValue map)
    {
        MillerMap options = new();
        switch (where)
        {
            case "env element array":
                options.Put("env", MillerValue.FromArray([array]));
                break;
            case "dir map":
                options.Put("dir", map);
                break;
            case "stdin_string array":
                options.Put("stdin_string", array);
                break;
            case "combined_output string":
                options.Put("combined_output", MillerValue.FromString("x"));
                break;
        }

        return options;
    }
}
