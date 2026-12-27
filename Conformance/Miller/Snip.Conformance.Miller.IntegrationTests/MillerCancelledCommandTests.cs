using System.Diagnostics;
using Snip.Api;

namespace Snip.Conformance.Miller;

/// <summary>
/// <c>snip data</c> in the .NET API, cancelled while it waits for a real command (ADR-0381): the run ends, and so does everything the
/// command started. mlr has nothing to compare with. Each command says that it runs by making a file, so nothing here depends on time.
/// The tests change this process's environment, which other tests' programs get, so they run alone.
/// </summary>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class MillerCancelledCommandTests
{
    /// <summary>How long anything may take on the busiest computer. The commands would take ten minutes.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    private readonly string folderVariable = $"SNIP_TEST_{Guid.NewGuid():N}";

    private readonly string? msystem = Environment.GetEnvironmentVariable("MSYSTEM");

    private string folder = string.Empty;

    /// <summary>
    /// Gets the command. Its child is what takes long: off Windows the child's number is in <c>started</c>; on Windows the child has
    /// <c>held</c> open for as long as it runs. The variable has the script's quoted name there, because quotes in the command itself reach
    /// <c>cmd</c> with a backslash before them.
    /// </summary>
    private string LongCommand => OperatingSystem.IsWindows()
        ? $"call %{this.folderVariable}%"
        : $"sleep 600 > \"${this.folderVariable}/held\" & echo $! > \"${this.folderVariable}/started\"; wait";

    /// <summary>
    /// Gets the command for MSYS2's <c>sh</c>, whose <c>sleep</c> has <c>held</c> open for as long as it runs: <c>sh</c> opens it before it
    /// starts <c>sleep</c> and says that it has.
    /// </summary>
    private string MsysLongCommand => $"{{ sleep 613 & echo x > \"${this.folderVariable}/started\"; wait; }} > \"${this.folderVariable}/held\"";

    private string WindowsScript => Path.Join(this.folder, "long.cmd");

    private string LongCommandInDsl => this.InDsl(this.LongCommand);

    private string InDsl(string command) => "\"" + command.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    [TestInitialize]
    public void CreateFolder()
    {
        this.folder = Directory.CreateTempSubdirectory("snip-cancelled-").FullName;
        string script = this.WindowsScript;
        File.WriteAllText(script, "@echo x> \"%~dp0started\"\r\n@ping -n 600 127.0.0.1 > \"%~dp0held\"\r\n");
        Environment.SetEnvironmentVariable(this.folderVariable, OperatingSystem.IsWindows() ? $"\"{script}\"" : this.folder);

        // In Git Bash the commands would run through its sh, and these are cmd's. The tests of sh set it again.
        Environment.SetEnvironmentVariable("MSYSTEM", null);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Environment.SetEnvironmentVariable(this.folderVariable, null);
        Environment.SetEnvironmentVariable("MSYSTEM", this.msystem);
        Directory.Delete(this.folder, recursive: true);
    }

    [TestMethod]
    public Task Run_SystemWaits_StopsWithItsCommand() => this.AssertStopsAsync("-n", "put", $"end{{print system({this.LongCommandInDsl})}}");

    [TestMethod]
    public Task Run_ExecWaits_StopsWithItsProgram()
    {
        if (!OperatingSystem.IsWindows())
        {
            return this.AssertStopsAsync("-n", "put", $"end{{print exec(\"sh\", [\"-c\", {this.LongCommandInDsl}])}}");
        }

        return this.AssertStopsAsync("-n", "put", $"end{{print exec(\"{this.WindowsScript.Replace('\\', '/')}\", [])}}");
    }

    [TestMethod]
    public Task Run_PrepipeWritesNothing_StopsWithItsCommand()
    {
        string input = Path.Join(this.folder, "in");
        File.WriteAllText(input, "a=1\n");
        return this.AssertStopsAsync("--prepipe", this.LongCommand, "cat", input);
    }

    [TestMethod]
    public Task Run_RedirectsCommandDoesNotEnd_StopsWithIt() => this.AssertStopsAsync("-n", "put", $"end{{print | {this.LongCommandInDsl}, 1}}");

    /// <summary>The pipe is soon full, and then a write waits.</summary>
    [TestMethod]
    public Task Run_TeesCommandReadsNothing_StopsWithIt() =>
        this.AssertStopsAsync("seqgen", "--start", "1", "--stop", "1000000000000000", "then", "tee", "-p", this.LongCommand, "then", "nothing");

    /// <summary>Opening a named pipe waits for a program that opens the other end.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_NamedPipeNobodyOpens_Stops()
    {
        string pipe = await this.MakeNamedPipeAsync();
        string input = Path.Join(this.folder, "in");
        await File.WriteAllTextAsync(input, "a=1\n", CancellationToken.None);
        await this.AssertRunStopsAsync("--records-per-batch", "1", "put", "-q", $"system(\"echo x > ${this.folderVariable}/started\")", input, pipe);
    }

    /// <summary>The other end is open and has written one record, so it is a read that waits.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_NamedPipeGivesNoMore_Stops()
    {
        string pipe = await this.MakeNamedPipeAsync();
        await using FileStream otherEnd = new(pipe, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, bufferSize: 0);
        await otherEnd.WriteAsync("a=1\n"u8.ToArray(), CancellationToken.None);

        await this.AssertRunStopsAsync("--records-per-batch", "1", "put", "-q", $"system(\"echo x > ${this.folderVariable}/started\")", pipe);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public Task Run_MsysSystemWaits_StopsWhatShStarted()
    {
        this.UseMsysSh();
        return this.AssertStopsAsync("-n", "put", $"end{{print system({this.InDsl(this.MsysLongCommand)})}}");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public Task Run_MsysExecWaits_StopsWhatShStarted()
    {
        this.UseMsysSh();
        return this.AssertStopsAsync("-n", "put", $"end{{print exec(\"sh\", [\"-c\", {this.InDsl(this.MsysLongCommand)}])}}");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public Task Run_MsysPrepipeWritesNothing_StopsWhatShStarted()
    {
        this.UseMsysSh();
        return this.AssertStopsAsync("--prepipe", this.MsysLongCommand, "cat", this.MakeInput());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public Task Run_MsysRedirectsCommandDoesNotEnd_StopsWhatShStarted()
    {
        this.UseMsysSh();
        return this.AssertStopsAsync("-n", "put", $"end{{print | {this.InDsl(this.MsysLongCommand)}, 1}}");
    }

    /// <summary>The run ends by itself, on the failed assertion, while the command still waits.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Run_MsysPrepipeNotReadToItsEnd_StopsWhatShStarted()
    {
        this.UseMsysSh();
        string command = $"exec 3> \"${this.folderVariable}/held\"; sleep 613 & echo x > \"${this.folderVariable}/started\"; echo a=1; wait";

        SnipResult result = await SnipClients.CreateDefault()
            .RunAsync(["data", "--records-per-batch", "1", "--prepipe", command, "put", "asserting_null($a)", this.MakeInput()], cancellationToken: CancellationToken.None)
            .WaitAsync(Limit, CancellationToken.None);

        Assert.AreEqual(1, result.ExitCode);
        Assert.IsTrue(File.Exists(Path.Join(this.folder, "started")), "The command did not start.");
        await this.AssertChildGoesAsync();
    }

    /// <summary>Has commands run through <c>sh</c>, as inside MSYS2, or ends the test Inconclusive where the PATH has none.</summary>
    private void UseMsysSh()
    {
        string[] directories = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        if (!directories.Any(directory => File.Exists(Path.Join(directory, "sh.exe"))))
        {
            Assert.Inconclusive("There is no sh in the PATH.");
        }

        Environment.SetEnvironmentVariable("MSYSTEM", "MSYS");
        Environment.SetEnvironmentVariable(this.folderVariable, this.folder);
    }

    private string MakeInput()
    {
        string input = Path.Join(this.folder, "in");
        File.WriteAllText(input, "a=1\n");
        return input;
    }

    private async Task AssertChildGoesAsync()
    {
        Stopwatch waited = Stopwatch.StartNew();
        while (this.ChildRuns())
        {
            Assert.IsLessThan(Limit, waited.Elapsed, "What the command started still runs.");
            await Task.Delay(50, CancellationToken.None);
        }
    }

    private async Task<string> MakeNamedPipeAsync()
    {
        string pipe = Path.Join(this.folder, "pipe");
        using Process make = Process.Start("mkfifo", [pipe]);
        await make.WaitForExitAsync(CancellationToken.None);
        return pipe;
    }

    private async Task AssertStopsAsync(params string[] arguments)
    {
        await this.AssertRunStopsAsync(arguments);
        await this.AssertChildGoesAsync();
    }

    private async Task AssertRunStopsAsync(params string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        Task<SnipResult> run = Task.Factory.StartNew(
            () => SnipClients.CreateDefault().RunAsync(["data", .. arguments], cancellationToken: cancelling.Token),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default).Unwrap();
        FileInfo started = new(Path.Join(this.folder, "started"));
        Stopwatch waited = Stopwatch.StartNew();
        while (!started.Exists || started.Length == 0)
        {
            Assert.IsFalse(run.IsCompleted, "The run ended before the command started.");
            Assert.IsLessThan(Limit, waited.Elapsed, "The command did not start.");
            await Task.Delay(50, CancellationToken.None);
            started.Refresh();
        }

        await cancelling.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(Limit, CancellationToken.None));
    }

    private bool ChildRuns()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using FileStream alone = new(Path.Join(this.folder, "held"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                return false;
            }

            using Process child = Process.GetProcessById(int.Parse(File.ReadAllText(Path.Join(this.folder, "started")), System.Globalization.CultureInfo.InvariantCulture));
            return !child.HasExited;
        }
        catch (IOException)
        {
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
