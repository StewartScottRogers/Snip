namespace Snip.Miller;

/// <summary>
/// <c>--no-shell</c> and <c>MLR_NO_SHELL</c> through <c>snip data</c>: no command reaches the system's processes.
/// Every expectation was measured from the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class CommandRefusingProcessesTests
{
    private const string SystemCall = "end{print system(\"c\")}";
    private const string Refused = "mlr: could not launch command \"c\" for pipe-to: piped redirects are disabled by --no-shell / MLR_NO_SHELL\n";

    /// <summary>Each way to start a program, first allowed, so the refusals below are known to be tested with commands that do start.</summary>
    [TestMethod]
    [DynamicData(nameof(WaysToStartAProgram))]
    public void Run_CommandsAllowed_StartsTheProgram(string[] chain, string output, string error)
    {
        FakeMillerSystem system = new();

        FakeMillerSystem.RunWith(system, "a=1\n", chain);

        Assert.AreEqual("c", system.StartedPrograms.Single(), $"Refused, it gives '{output}{error}'.");
    }

    [TestMethod]
    [DynamicData(nameof(WaysToStartAProgram))]
    public void Run_NoShellFlag_StartsNoProgram(string[] chain, string output, string error) =>
        AssertRefuses(new FakeMillerSystem(), ["--no-shell", .. chain], output, error);

    [TestMethod]
    [DynamicData(nameof(WaysToStartAProgram))]
    public void Run_NoShellVariable_StartsNoProgram(string[] chain, string output, string error) =>
        AssertRefuses(WithVariable("1"), chain, output, error);

    [TestMethod]
    [DynamicData(nameof(WaysToStartAProgram))]
    public void Run_NoShellFlagAndVariable_StartsNoProgram(string[] chain, string output, string error) =>
        AssertRefuses(WithVariable("1"), ["--no-shell", .. chain], output, error);

    [TestMethod]
    [DataRow("1", true)]
    [DataRow("true", true)]
    [DataRow("True", true)]
    [DataRow("TRUE", true)]
    [DataRow("yes", true)]
    [DataRow("Yes", true)]
    [DataRow("YES", true)]
    [DataRow("", false)]
    [DataRow("0", false)]
    [DataRow("false", false)]
    [DataRow("no", false)]
    [DataRow("on", false)]
    [DataRow("tRUE", false)]
    [DataRow(" 1", false)]
    public void Run_NoShellVariable_CountsOnlyMlrsValues(string value, bool refuses)
    {
        FakeMillerSystem system = WithVariable(value);

        (_, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "-n", "put", SystemCall);

        Assert.AreEqual(refuses ? "(error)\n" : "ran c\n", output);
        Assert.HasCount(refuses ? 0 : 1, system.StartedPrograms);
    }

    /// <summary>A verb that takes main flags takes this one for the whole run, the verbs before it included.</summary>
    [TestMethod]
    [DataRow("-n", "put", "--no-shell", SystemCall)]
    [DataRow("-n", "put", "--no-shell", "-e", SystemCall)]
    [DataRow("-n", "put", SystemCall, "then", "put", "--no-shell", "true")]
    [DataRow("-n", "put", SystemCall, "then", "filter", "--no-shell", "true")]
    [DataRow("-n", "put", SystemCall, "then", "tee", "--no-shell", "x")]
    [DataRow("-n", "put", SystemCall, "then", "split", "--no-shell", "-n", "1")]
    [DataRow("-n", "put", SystemCall, "then", "join", "--no-shell", "-j", "a", "-f", "in.csv")]
    [DataRow("-n", "put", SystemCall, "--", "--no-shell")]
    [DataRow("-n", "put", SystemCall, "--", "--no-shell", "then", "cat")]
    [DataRow("-s", "arguments", "put", SystemCall)]
    public void Run_NoShellFlagElsewhere_StartsNoProgram(params string[] arguments)
    {
        FakeMillerSystem system = new();
        system.Files.Files["arguments"] = "--no-shell -n\n";

        AssertRefuses(system, arguments, "(error)\n", string.Empty);
    }

    /// <summary><c>tee -p</c> starts its command while the chain is built, before the later verb is.</summary>
    [TestMethod]
    public void Run_NoShellFlagAfterTeeToACommand_StartsNoProgram() =>
        AssertRefuses(new FakeMillerSystem(), ["tee", "-p", "c", "then", "put", "--no-shell", "true"], string.Empty, Refused);

    [TestMethod]
    [DataRow("put", "-s", "x=--no-shell", SystemCall)]
    [DataRow("--ofs", "--no-shell", "put", SystemCall)]
    public void Run_NoShellAsAValue_IsNotTheFlag(params string[] arguments)
    {
        FakeMillerSystem system = new();

        FakeMillerSystem.RunWith(system, string.Empty, ["-n", .. arguments]);

        Assert.AreEqual("c", system.StartedPrograms.Single());
    }

    [TestMethod]
    [DataRow("no-shell\n", new string[0], true, DisplayName = "line")]
    [DataRow("[p]\n--no-shell\n", new[] { "--profile", "p" }, true, DisplayName = "profile asked for")]
    [DataRow("[p]\n--no-shell\n", new string[0], false, DisplayName = "profile not asked for")]
    [DataRow("no-shell\n", new[] { "--norc" }, false, DisplayName = "--norc")]
    public void Run_NoShellInMlrrc_CountsWhenItIsRead(string mlrrc, string[] flags, bool refuses)
    {
        FakeMillerSystem system = new();
        system.Variables["MLRRC"] = "rc";
        system.Files.Files["rc"] = mlrrc;

        FakeMillerSystem.RunWith(system, string.Empty, ["-n", .. flags, "put", SystemCall]);

        Assert.HasCount(refuses ? 0 : 1, system.StartedPrograms);
    }

    [TestMethod]
    [DataRow("ENV[\"MLR_NO_SHELL\"]=\"0\"")]
    [DataRow("ENV[\"MLR_NO_SHELL\"]=\"\"")]
    [DataRow("unset ENV[\"MLR_NO_SHELL\"]")]
    public void Run_ProgramChangesTheVariable_StillStartsNoProgram(string statement)
    {
        AssertRefuses(WithVariable("1"), ["-n", "put", $"begin{{{statement}}}", "then", "put", SystemCall], "(error)\n", string.Empty);
        AssertRefuses(WithVariable("1"), ["-n", "put", $"end{{{statement}; print | \"c\", 1}}"], string.Empty, Refused);
        AssertRefuses(new FakeMillerSystem(), ["-n", "--no-shell", "put", $"end{{{statement}; print system(\"c\")}}"], "(error)\n", string.Empty);
    }

    /// <summary>The functions ask <c>CommandsAreDisabled</c> first; a caller that does not still starts nothing.</summary>
    [TestMethod]
    public void RunShellCommandAndRunProgram_AskedAllTheSame_StartNothing()
    {
        FakeMillerSystem system = new();
        CommandRefusingProcesses processes = new(system);

        Assert.IsTrue(processes.CommandsAreDisabled);
        Assert.IsNull(processes.RunShellCommand("c"));
        Assert.IsNull(processes.RunProgram(new Dsl.Functions.MillerProgramRequest("c", [], null, null, null, false)));
        Assert.IsEmpty(system.StartedPrograms);
    }

    [TestMethod]
    public void Run_ProgramSetsTheVariable_StillStartsPrograms()
    {
        FakeMillerSystem system = new();

        FakeMillerSystem.RunWith(system, string.Empty, "-n", "put", "end{ENV[\"MLR_NO_SHELL\"]=\"1\"; print system(\"c\")}");

        Assert.AreEqual("c", system.StartedPrograms.Single());
    }

    [TestMethod]
    public void Run_NoShell_HostNameAndOperatingSystemStillAnswer() =>
        AssertRefuses(new FakeMillerSystem(), ["-n", "--no-shell", "put", "end{print hostname().\" \".os()}"], "fakehost windows\n", string.Empty);

    [TestMethod]
    public void EndCommands_IsPassedOn()
    {
        FakeMillerSystem system = new();
        CancellationToken cancellation = new(true);

        new CommandRefusingProcesses(system).EndCommands(cancellation);

        Assert.AreEqual(cancellation, system.EndedRuns.Single());
    }

    private static IEnumerable<object[]> WaysToStartAProgram()
    {
        yield return [new[] { "-n", "put", SystemCall }, "(error)\n", string.Empty];
        yield return [new[] { "-n", "put", "end{print exec(\"c\", [\"x\"])}" }, "(error)\n", string.Empty];
        yield return [new[] { "-n", "put", "-s", "command=c", "end{print system(@command)}" }, "(error)\n", string.Empty];
        yield return [new[] { "put", "-q", "print | \"c\", $a" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "printn | \"c\", $a" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "dump | \"c\", $*" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "tee | \"c\", $*" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "emit | \"c\", $*" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "emitp | \"c\", mapsum($*, {})" }, string.Empty, Refused];
        yield return [new[] { "put", "-q", "@c = 1; emitf | \"c\", @c" }, string.Empty, Refused];
        yield return [new[] { "filter", "-q", "print | \"c\", $a; true" }, string.Empty, Refused];
        yield return [new[] { "tee", "-p", "c" }, string.Empty, Refused];
    }

    private static FakeMillerSystem WithVariable(string value)
    {
        FakeMillerSystem system = new();
        system.Variables["MLR_NO_SHELL"] = value;
        return system;
    }

    private static void AssertRefuses(FakeMillerSystem system, string[] arguments, string output, string error)
    {
        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, "a=1\n", arguments);

        Assert.AreEqual((error.Length == 0 ? 0 : 1, output, error), result);
        Assert.IsEmpty(system.StartedPrograms);
    }
}
