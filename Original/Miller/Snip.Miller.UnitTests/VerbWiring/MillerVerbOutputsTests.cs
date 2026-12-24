namespace Snip.Miller.VerbWiring;

/// <summary>What <c>tee</c> and <c>split</c> write to, through <c>snip data</c>; every message is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerVerbOutputsTests
{
    [TestMethod]
    public void StartCommand_GivesTheCommandTheRecordsAndNothingElse()
    {
        FakeMillerSystem system = new();

        Assert.AreEqual(0, FakeMillerSystem.RunWith(system, "a\n$(rm x); &\n", "--csv", "tee", "-p", "sort -r").ExitCode);

        Assert.AreEqual(("sort -r", "a\n$(rm x); &\n"), system.Pipes.Single());
    }

    [TestMethod]
    [DataRow(new[] { "--no-shell", "tee", "-p", "sort" }, null, DisplayName = "main flag")]
    [DataRow(new[] { "tee", "--no-shell", "-p", "sort" }, null, DisplayName = "the verb's flag")]
    [DataRow(new[] { "tee", "-p", "sort" }, "1", DisplayName = "MLR_NO_SHELL")]
    public void StartCommand_CommandsDisabled_IsRefused(string[] arguments, string? variable)
    {
        FakeMillerSystem system = new();
        if (variable is not null)
        {
            system.Variables["MLR_NO_SHELL"] = variable;
        }

        (int exitCode, _, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((1, "mlr: could not launch command \"sort\" for pipe-to: piped redirects are disabled by --no-shell / MLR_NO_SHELL\n"), (exitCode, error));
        Assert.IsEmpty(system.Pipes);
    }

    [TestMethod]
    public void Write_FormatThatDoesNotExist_StopsTheRun()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "tee", "-o", "nosuch", "x", "in.csv");

        Assert.AreEqual((1, string.Empty, "mlr: error writing to tee \"> x\":\noutput file format \"nosuch\" not found\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Close_NoRecordCame_LeavesAnEmptyFile()
    {
        FakeMillerSystem system = new();

        Assert.AreEqual(0, FakeMillerSystem.RunWith(system, string.Empty, "-n", "--ojson", "tee", "x").ExitCode);

        Assert.AreEqual(string.Empty, system.Files.Files["x"]);
    }

    /// <summary>A disk that fills up is found out when the file is closed, as mlr finds it, and later records are not tried.</summary>
    [TestMethod]
    [DataRow(true, false, "disk full")]
    [DataRow(false, true, "close failed")]
    [DataRow(true, true, "disk full")]
    public void Close_WritingFailed_ReportsTheFirstFailure(bool failsToWrite, bool failsToClose, string expected)
    {
        FakeMillerSystem system = new();
        FailingWriter writer = new(failsToWrite, failsToClose);
        MillerSystem surroundings = system.System with { Processes = new FailingPipes(system, writer) };
        using StringReader input = new(FakeMillerSystem.InCsv);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new MillerCommand(surroundings).Run(new Command.Abstractions.SnipInvocation(["--icsv", "--ojsonl", "tee", "-p", "c"], input, output, error, CancellationToken.None));

        Assert.AreEqual((1, $"mlr: error closing tee \"| c\":\n{expected}\n"), (exitCode, error.ToString()));
        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", output.ToString());
        Assert.IsTrue(writer.IsDisposed);
    }

    private sealed class FailingWriter(bool failsToWrite, bool failsToClose) : StringWriter
    {
        public bool IsDisposed { get; private set; }

        public override void Write(char value) => this.Write(value.ToString());

        public override void Write(string? value)
        {
            if (failsToWrite)
            {
                throw new IOException("disk full");
            }
        }

        protected override void Dispose(bool disposing)
        {
            this.IsDisposed = true;
            base.Dispose(disposing);
            if (failsToClose)
            {
                throw new IOException("close failed");
            }
        }
    }

    private sealed class FailingPipes(FakeMillerSystem system, TextWriter writer) : IMillerProcesses
    {
        public string? HostName => system.HostName;

        public string OperatingSystemName => system.OperatingSystemName;

        public string? RunShellCommand(string commandLine) => null;

        public string? RunProgram(Dsl.Functions.MillerProgramRequest request) => null;

        public TextWriter Start(string command) => writer;

        public bool ShellIsCmd => false;

        public Stream StartReading(string command, string? inputFile, TextReader standardInput) => Stream.Null;

        public void EndCommands(CancellationToken cancellation)
        {
        }
    }
}
