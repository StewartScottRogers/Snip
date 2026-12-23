using System.Collections;
using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Evaluator;

namespace Snip.Miller;

[TestClass]
public sealed class MillerRunEnvironmentTests
{
    [TestMethod]
    public void Set_AndUnset_LeaveTheProcessAndAnotherCopyAlone()
    {
        string name = UniqueName();
        MillerRunEnvironment first = MillerRunEnvironment.CopyOfThisProcess();
        MillerRunEnvironment second = MillerRunEnvironment.CopyOfThisProcess();
        string? path = Environment.GetEnvironmentVariable("PATH");

        first.Set(name, "x");
        first.Unset("PATH");

        Assert.AreEqual("x", first.Get(name));
        Assert.IsNull(first.Get("PATH"));
        Assert.IsNull(second.Get(name));
        Assert.AreEqual(path, second.Get("PATH"));
        Assert.IsNull(Environment.GetEnvironmentVariable(name));
        Assert.AreEqual(path, Environment.GetEnvironmentVariable("PATH"));
    }

    [TestMethod]
    [DataRow(true, "x")]
    [DataRow(false, null)]
    public void Get_NameInOtherLetterCase_FindsItOnWindowsOnly(bool onWindows, string? expected) =>
        Assert.AreEqual(expected, new MillerRunEnvironment(new Hashtable { ["Name"] = "x" }, onWindows).Get("NAME"));

    // Measured with mlr 6.24.0 on Windows; elsewhere Go gives EINVAL's text for each.
    [TestMethod]
    [DataRow(true, "a=b", "c", "mlr: setenv: The parameter is incorrect.\n")]
    [DataRow(false, "a=b", "c", "mlr: setenv: invalid argument\n")]
    [DataRow(true, "a", "b\0c", "mlr: setenv: invalid argument\n")]
    [DataRow(true, "a\0b", "c", "mlr: setenv: invalid argument\n")]
    public void Set_VariableTheSystemRefuses_StopsWithMlrsMessage(bool onWindows, string name, string value, string expected)
    {
        MillerRunEnvironment environment = new(new Hashtable(), onWindows);

        MillerDslException exception = Assert.ThrowsExactly<MillerDslException>(() => environment.Set(name, value));

        Assert.AreEqual(expected, exception.StandardErrorText);
        Assert.IsTrue(exception.WritesEarlierOutput);
        Assert.IsNull(environment.Get(name));
    }

    [TestMethod]
    public void CopyTo_ChildsVariables_ReplacesThemWithTheRuns()
    {
        MillerRunEnvironment environment = new(new Hashtable { ["KEPT"] = "1", ["GONE"] = "2" }, onWindows: false);
        environment.Set("ADDED", "3");
        environment.Unset("GONE");
        Dictionary<string, string?> child = new() { ["GONE"] = "2", ["PARENT"] = "4" };

        environment.CopyTo(child);

        CollectionAssert.AreEquivalent(new Dictionary<string, string?> { ["KEPT"] = "1", ["ADDED"] = "3" }, child);
    }

    [TestMethod]
    public void Run_AfterARunThatChangedTheVariables_SeesTheProcessesOwn()
    {
        string name = UniqueName();
        MillerCommand command = new();

        string first = Output(command, "-n", "--tz", "UTC", "put", $"end{{ENV[\"{name}\"] = \"x\"; unset ENV[\"PATH\"]; print ENV[\"{name}\"].ENV[\"PATH\"].ENV[\"TZ\"]}}");
        string second = Output(command, "-n", "put", $"end{{print ENV[\"{name}\"]; print ENV[\"PATH\"]; print ENV[\"TZ\"]}}");

        Assert.AreEqual("xUTC\n", first);
        Assert.AreEqual($"\n{Environment.GetEnvironmentVariable("PATH")}\n{Environment.GetEnvironmentVariable("TZ")}\n", second);
    }

    // The process's own variable is set, so this test runs apart from the others.
    [TestMethod]
    [DoNotParallelize]
    public void Run_AfterARunThatUnsetMlrNoShell_StillStartsNoProgram()
    {
        string? before = Environment.GetEnvironmentVariable("MLR_NO_SHELL");
        Environment.SetEnvironmentVariable("MLR_NO_SHELL", "1");
        try
        {
            MillerCommand command = new();

            string first = Output(command, "-n", "put", "end{unset ENV[\"MLR_NO_SHELL\"]; print ENV[\"MLR_NO_SHELL\"]}");
            string second = Output(command, "-n", "put", "end{print system(\"echo ran\")}");

            Assert.AreEqual("\n", first);
            Assert.AreEqual("(error)\n", second);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MLR_NO_SHELL", before);
        }
    }

    [TestMethod]
    public void Run_TwoRunsAtOnce_NeitherSeesTheOthersValue()
    {
        string name = UniqueName();
        MillerCommand command = new();
        string[] values = [.. Enumerable.Range(0, 16).Select(number => $"v{number}")];
        string[] outputs = new string[values.Length];

        Parallel.For(0, values.Length, index => outputs[index] = Output(
            command, "-n", "put", $"end{{before = ENV[\"{name}\"]; ENV[\"{name}\"] = \"{values[index]}\"; for (int i = 0; i < 2000; i += 1) {{if (ENV[\"{name}\"] != \"{values[index]}\") {{print \"leak\"}}}} print before.ENV[\"{name}\"]}}"));

        CollectionAssert.AreEqual(values.Select(value => value + "\n").ToArray(), outputs);
    }

    private static string UniqueName() => $"SNIP_TEST_{Guid.NewGuid():N}";

    private static string Output(MillerCommand command, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        using StringReader input = new(string.Empty);
        int exitCode = command.Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        Assert.AreEqual((0, string.Empty), (exitCode, error.ToString()));
        return output.ToString();
    }
}
