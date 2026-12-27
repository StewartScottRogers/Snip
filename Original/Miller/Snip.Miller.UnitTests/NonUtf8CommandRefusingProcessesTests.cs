using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>Off Windows, no program is started with a text .NET would change, which could name another file (ADR-0481).</summary>
[TestClass]
public sealed class NonUtf8CommandRefusingProcessesTests
{
    private const string Bad = "rm bad\uDCFF";

    private const string Good = "rm bad\uFFFD";

    private const string Message = "the command is not UTF-8, and snip data would run another one";

    private readonly FakeMillerSystem system = new();

    private readonly Dictionary<string, string?> variables = new(StringComparer.Ordinal);

    [TestMethod]
    public void Commands_HoldingAByteOutsideUtf8_StartNothing()
    {
        NonUtf8CommandRefusingProcesses processes = this.Make(windows: false);

        Assert.IsNull(processes.RunShellCommand(Bad));
        Assert.AreEqual(Message, Assert.ThrowsExactly<IOException>(() => processes.Start(Bad)).Message);
        Assert.AreEqual(Message, Assert.ThrowsExactly<IOException>(() => processes.StartReading(Bad, null, TextReader.Null)).Message);
        Assert.IsEmpty(this.system.StartedPrograms);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void RunProgram_AnyTextHoldingAByteOutsideUtf8_StartsNothing(int which)
    {
        string Text(int place) => place == which ? Bad : Good;
        MillerProgramRequest request = new(Text(0), [Text(1)], [Text(2)], Text(3), null, false);

        Assert.IsNull(this.Make(windows: false).RunProgram(request));
        Assert.IsEmpty(this.system.StartedPrograms);
    }

    [TestMethod]
    public void Commands_WithAVariableHoldingAByteOutsideUtf8_StartNothing()
    {
        this.variables["F"] = Bad;

        Assert.IsNull(this.Make(windows: false).RunShellCommand(Good));
        Assert.IsEmpty(this.system.StartedPrograms);
    }

    [TestMethod]
    [DataRow(false, Good)]
    [DataRow(true, null)]
    public void Commands_ThatDotNetPassesUnchangedOrOnWindows_AreStarted(bool windows, string? given)
    {
        string command = given ?? Bad;
        NonUtf8CommandRefusingProcesses processes = this.Make(windows);

        Assert.AreEqual($"ran {command}\n", processes.RunShellCommand(command));
        Assert.IsNull(processes.RunProgram(new MillerProgramRequest(command, [], null, null, null, false)));
        processes.Start(command).Dispose();
        processes.StartReading(command, null, TextReader.Null).Dispose();

        CollectionAssert.AreEqual(new[] { command, command, command, command }, this.system.StartedPrograms);
    }

    [TestMethod]
    public void Questions_AreAnsweredByTheProcessesBehind()
    {
        this.system.ShellIsCmd = true;
        NonUtf8CommandRefusingProcesses processes = this.Make(windows: false);

        Assert.AreEqual(("fakehost", "windows", true, false), (processes.HostName, processes.OperatingSystemName, processes.ShellIsCmd, processes.CommandsAreDisabled));
        processes.EndCommands();
        Assert.AreEqual(1, this.system.EndedRuns);
    }

    private NonUtf8CommandRefusingProcesses Make(bool windows) => new(this.system, windows, copy =>
    {
        foreach (KeyValuePair<string, string?> variable in this.variables)
        {
            copy[variable.Key] = variable.Value;
        }
    });
}
