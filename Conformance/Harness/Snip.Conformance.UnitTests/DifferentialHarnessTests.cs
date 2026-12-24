namespace Snip.Conformance;

[TestClass]
public sealed class DifferentialHarnessTests
{
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder().AddFile("a.txt", "a");

    [TestMethod]
    public async Task RunAsync_BothPrograms_GetTheSameInputsAndOnlySnipGetsTheSubcommand()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(_ => new ProcessResult(0, default, default));
        DifferentialCase differentialCase = new(["find"], ["-e", "txt"])
        {
            StandardInput = new byte[] { 1, 2 },
            Environment = new Dictionary<string, string?> { ["NO_COLOR"] = "1" },
        };

        DifferentialOutcome outcome = await new DifferentialHarness(runner, "fd", "snip")
            .RunAsync(differentialCase, Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.IsTrue(outcome.IsMatch);
        Assert.HasCount(2, runner.Commands);
        Assert.AreEqual("fd", runner.Commands[0].ExecutablePath);
        CollectionAssert.AreEqual(new[] { "-e", "txt" }, runner.Commands[0].Arguments.ToArray());
        Assert.AreEqual("snip", runner.Commands[1].ExecutablePath);
        CollectionAssert.AreEqual(new[] { "find", "-e", "txt" }, runner.Commands[1].Arguments.ToArray());
        foreach (ProcessCommand command in runner.Commands)
        {
            Assert.AreEqual(temporary.FixturePath, command.WorkingDirectory);
            Assert.AreEqual(differentialCase.StandardInput, command.StandardInput);
            Assert.AreSame(differentialCase.Environment, command.Environment);
        }
    }

    [TestMethod]
    public async Task RunAsync_UpstreamDeletesAFile_SnipStillSeesTheWholeFixture()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(command =>
        {
            string file = Path.Combine(command.WorkingDirectory, "a.txt");
            bool isPresent = File.Exists(file);
            File.Delete(file);
            return new ProcessResult(isPresent ? 0 : 1, default, default);
        });

        DifferentialOutcome outcome = await new DifferentialHarness(runner, "fd", "snip")
            .RunAsync(new DifferentialCase(["find"], []), Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.AreEqual(0, outcome.Snip.ExitCode);
        Assert.IsFalse(Path.Exists(temporary.FixturePath));
    }

    [TestMethod]
    public async Task RunAsync_ResultsDiffer_ReportsUpstreamAsExpected()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(command => new ProcessResult(command.ExecutablePath == "fd" ? 0 : 2, default, default));

        DifferentialOutcome outcome = await new DifferentialHarness(runner, "fd", "snip")
            .RunAsync(new DifferentialCase(["find"], []), Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.IsFalse(outcome.IsMatch);
        Assert.AreEqual("exit code: upstream 0, snip 2\n", outcome.DifferenceReport);
        Assert.AreEqual(0, outcome.Upstream.ExitCode);
    }

    [TestMethod]
    public async Task RunAsync_ProgramsWriteDifferentFilesAndTheOptionIsOff_Matches()
    {
        using TemporaryDirectory temporary = new();

        DifferentialOutcome outcome = await new DifferentialHarness(new FakeProcessRunner(WriteFileNamedAfterTheProgram), "fd", "snip")
            .RunAsync(new DifferentialCase(["find"], []), Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
    }

    [TestMethod]
    public async Task RunAsync_ProgramsWriteDifferentFilesAndTheOptionIsOn_ReportsThem()
    {
        using TemporaryDirectory temporary = new();
        DifferentialCase differentialCase = new(["find"], []) { ComparesWrittenFiles = true };

        DifferentialOutcome outcome = await new DifferentialHarness(new FakeProcessRunner(WriteFileNamedAfterTheProgram), "fd", "snip")
            .RunAsync(differentialCase, Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.IsFalse(outcome.IsMatch);
        Assert.AreEqual(
            "file fd.txt: missing from snip's tree\nfile snip.txt: only in snip's tree\n",
            outcome.DifferenceReport);
        Assert.IsFalse(Path.Exists(temporary.FixturePath));
    }

    [TestMethod]
    public async Task RunAsync_ProgramsWriteTheSameFilesAndTheOptionIsOn_Matches()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(command =>
        {
            File.WriteAllText(Path.Combine(command.WorkingDirectory, "out.txt"), "same");
            return new ProcessResult(0, default, default);
        });
        DifferentialCase differentialCase = new(["find"], []) { ComparesWrittenFiles = true };

        DifferentialOutcome outcome = await new DifferentialHarness(runner, "fd", "snip")
            .RunAsync(differentialCase, Fixture, temporary.FixturePath, CancellationToken.None);

        Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
    }

    [TestMethod]
    public async Task RunAsync_UpstreamGivesNoAnswerFirst_RunsItAgainOnAFreshFixtureAndSnipOnce()
    {
        using TemporaryDirectory temporary = new();
        int upstreamRuns = 0;
        FakeProcessRunner runner = new(command =>
        {
            string file = Path.Combine(command.WorkingDirectory, "a.txt");
            Assert.AreEqual("a", File.ReadAllText(file));
            if (command.ExecutablePath == "fd" && ++upstreamRuns <= 2)
            {
                File.WriteAllText(file, "half written");
                return NoAnswer;
            }

            return new ProcessResult(0, default, default);
        });

        DifferentialOutcome outcome = await RunRepeatingAsync(runner, temporary);

        Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
        CollectionAssert.AreEqual(new[] { "fd", "fd", "fd", "snip" }, runner.Commands.Select(command => command.ExecutablePath).ToArray());
    }

    [TestMethod]
    public async Task RunAsync_UpstreamNeverAnswers_IsADifferenceEvenWhenSnipGivesTheSame()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(_ => NoAnswer);

        DifferentialOutcome outcome = await RunRepeatingAsync(runner, temporary);

        Assert.IsFalse(outcome.IsMatch);
        Assert.AreEqual("the upstream gave no answer in 5 runs; its last run is shown\n", outcome.DifferenceReport);
        CollectionAssert.AreEqual(new[] { "fd", "fd", "fd", "fd", "fd", "snip" }, runner.Commands.Select(command => command.ExecutablePath).ToArray());
    }

    [TestMethod]
    public async Task RunAsync_UpstreamAnswersAfterARepeatAndSnipDiffers_ReportsTheDifference()
    {
        using TemporaryDirectory temporary = new();
        int runs = 0;
        FakeProcessRunner runner = new(_ => ++runs == 1 ? NoAnswer : new ProcessResult(runs == 2 ? 0 : 1, default, default));

        DifferentialOutcome outcome = await RunRepeatingAsync(runner, temporary);

        Assert.AreEqual("exit code: upstream 0, snip 1\n", outcome.DifferenceReport);
    }

    [TestMethod]
    public async Task RunAsync_OnlySnipGivesNoAnswer_IsADifferenceAndNothingRunsAgain()
    {
        using TemporaryDirectory temporary = new();
        FakeProcessRunner runner = new(command => command.ExecutablePath == "snip" ? NoAnswer : new ProcessResult(0, default, default));

        DifferentialOutcome outcome = await RunRepeatingAsync(runner, temporary);

        Assert.AreEqual("exit code: upstream 0, snip 99\n", outcome.DifferenceReport);
        Assert.HasCount(2, runner.Commands);
    }

    private static ProcessResult NoAnswer => new(99, default, default);

    private static Task<DifferentialOutcome> RunRepeatingAsync(FakeProcessRunner runner, TemporaryDirectory temporary) =>
        new DifferentialHarness(runner, "fd", "snip").RunAsync(
            new DifferentialCase(["find"], []) { UpstreamGaveNoAnswer = result => result.ExitCode == 99 }, Fixture, temporary.FixturePath, CancellationToken.None);

    private static ProcessResult WriteFileNamedAfterTheProgram(ProcessCommand command)
    {
        File.WriteAllText(Path.Combine(command.WorkingDirectory, command.ExecutablePath + ".txt"), "x");
        return new ProcessResult(0, default, default);
    }

    private sealed class FakeProcessRunner(Func<ProcessCommand, ProcessResult> run) : IProcessRunner
    {
        public List<ProcessCommand> Commands { get; } = [];

        public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            Commands.Add(command);
            return Task.FromResult(run(command));
        }
    }
}
