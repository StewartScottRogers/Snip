using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Snip.Command.Abstractions;
using Snip.Miller;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>--prepipe</c> and <c>--prepipex</c> with the pinned mlr 6.24.0, through each platform's shell. What a file's name could
/// make a shell run appends a line to a file beside the fixture, so a name that ran is seen whatever the two programs printed.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerPrepipeDifferentialTests
{
    private const string Payload = "echo x>> ../started.txt";

    private static readonly byte[] Gzipped = Gzip("a=1\na=2\n");

    /// <summary>Inside MSYS2, mlr runs commands through <c>sh</c>; the tests choose <c>cmd.exe</c> on Windows.</summary>
    private static readonly Dictionary<string, string?> PlatformShell = new() { ["MSYSTEM"] = null };

    private static readonly string Reverse = OperatingSystem.IsWindows() ? @"C:\Windows\System32\sort.exe /r" : "sort -r";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("p")]
    [DataRow("sp ace")]
    [DataRow("it's a")]
    [DataRow("pct%PATH%")]
    [DataRow("a&b")]
    [DataRow("x!y^z")]
    [DataRow("$(echo x)`echo x`;echo x")]
    [DataRow("dir")]
    [DataRow("nosuch")]
    [DataRow("file://p")]
    public async Task Run_Prepipe_ReadsTheFileAsMlr(string fileName)
    {
        await this.AssertStartsNothingElseAsync(["--prepipe", Reverse, "cat", fileName]);
        await this.AssertStartsNothingElseAsync(["--prepipe", Reverse, "put", "$f = FILENAME . FNR", "p", fileName, "p"]);
    }

    /// <summary>The names need not exist: what matters is what the shell makes of them. mlr splits an
    /// unquoted argument with a quote on Windows before it reads it, so such a name has a space, which makes the harness quote it.</summary>
    [TestMethod]
    [DataRow("p")]
    [DataRow("sp ace")]
    [DataRow("it's a")]
    [DataRow("pct%PATH%")]
    [DataRow("a&b")]
    [DataRow("a|b")]
    [DataRow("a^b")]
    [DataRow("a!b")]
    [DataRow("a<b>c")]
    [DataRow("q\"z")]
    [DataRow("back \\slash\\")]
    [DataRow("~")]
    [DataRow("'; " + Payload + "; '")]
    [DataRow("\"& " + Payload + " &\"")]
    [DataRow("$(" + Payload + ")")]
    [DataRow("`" + Payload + "`")]
    [DataRow("p; " + Payload)]
    [DataRow("p | " + Payload)]
    [DataRow("p\n" + Payload)]
    [DataRow("p\ncd .")]
    public async Task Run_Prepipex_NamesTheFileAsMlr(string fileName)
    {
        await this.AssertStartsNothingElseAsync(["--inidx", "--ojson", "--prepipex", "echo", "cat", fileName]);
        await this.AssertStartsNothingElseAsync(["--prepipex", OperatingSystem.IsWindows() ? "type" : "cat", "cat", fileName]);
    }

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public async Task Run_NameStartingWithADash_IsNoOptionAsMlr(string flag)
    {
        await this.AssertStartsNothingElseAsync(["--files", "dashed", flag, Reverse, "cat"]);
        await this.AssertStartsNothingElseAsync(["--files", "dashed", "--inidx", "--ojson", flag, "echo", "cat"]);
    }

    [TestMethod]
    [DataRow("sp ace")]
    [DataRow("it's a")]
    [DataRow("a&b")]
    [DataRow("pct%PATH%")]
    [DataRow("'; " + Payload + "; '")]
    [DataRow("$(" + Payload + ")")]
    [DataRow("p\n" + Payload)]
    public async Task Run_PrepipexInsideMsys_NamesTheFileAsMlr(string fileName) =>
        Assert.AreEqual(0, (await this.RunAsync(new Dictionary<string, string?> { ["MSYSTEM"] = "UCRT64" }, string.Empty, ["--inidx", "--ojson", "--prepipex", "echo", "cat", fileName])).StartedCommands);

    [TestMethod]
    [DataRow("--prepipe", "gzip -dc", "cat", "gz")]
    [DataRow("--prepipex", "gzip -dc", "cat", "gz")]
    [DataRow("--prepipe-gunzip", "cat", "gz")]
    [DataRow("--prepipe-zcat", "cat", "gz")]
    [DataRow("--prepipe", "exit 3", "cat", "p")]
    [DataRow("--prepipex", "exit 3 &", "cat", "p")]
    [DataRow("--prepipe", "nosuchcommand", "cat", "p")]
    [DataRow("--prepipe", "", "cat", "p")]
    [DataRow("--prepipe", "sort", "--gzin", "cat", "p")]
    [DataRow("--gzin", "--prepipe", "sort", "cat", "p")]
    [DataRow("--prepipe", "sort", "--zstdin", "cat", "p")]
    [DataRow("--prepipex", "echo", "--prepipe", "sort", "cat", "p")]
    [DataRow("--prepipe", "sort", "--prepipex", "echo", "cat", "p")]
    [DataRow("--prepipe", "sort", "cat", "nosuch", "p", "nosuch2")]
    [DataRow("--prepipe", "echo a=1", "cat", "p", "p")]
    [DataRow("-n", "--prepipe", Payload, "cat", "p")]
    [DataRow("--prepipe", "sort", "head", "-n", "1", "then", "put", "-q", "end{print NR}", "p", "p")]
    public async Task Run_CommandsAndFlags_BehaveAsMlr(params string[] arguments) => await this.AssertStartsNothingElseAsync(arguments);

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public async Task Run_StandardInput_IsTheCommandsAsMlr(string flag)
    {
        ProcessResult result = (await this.RunAsync(PlatformShell, "a=1\na=2\n", [flag, Reverse, "cat"])).Result;

        Assert.AreEqual("a=2\na=1\n", Encoding.UTF8.GetString(result.StandardOutput.Span).ReplaceLineEndings("\n"));
    }

    /// <summary>A command that writes for ever ends without a word when <c>head</c> has what it needs. Windows has no such command of its own.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("--prepipe", "yes a=1", "dkvp")]
    [DataRow("--prepipex", "yes a=1 #", "dkvp")]
    [DataRow("--prepipe", "yes '{\"a\":1}'", "json")]
    [DataRow("--prepipe", "yes a", "csv")]
    [DataRow("--prepipe", "yes 'a 1\n'", "xtab")]
    public async Task Run_CommandWritesForEver_EndsWithHeadAsMlr(string flag, string command, string format) =>
        await this.AssertStartsNothingElseAsync(["-i", format, "--ojson", flag, command, "head", "-n", "1", "p"]);

    /// <summary>
    /// A command's output is read on after <c>head</c> is done, as a file is. mlr printed 5000 in 100 of 100 runs of the first on Windows and 197 of 200 on Linux,
    /// where it otherwise printed 3000, 4000 or 4500, and always for the second (ADR-0451).
    /// </summary>
    [TestMethod]
    [Timeout(120_000)]
    [DataRow("records", "put", "-q", "@c+=1;emit $*;end{print @c}", "then", "head", "-n", "1", "then", "put", "-q", "false", DisplayName = "put counts before head")]
    [DataRow("list.json", "--ijson", "--ojsonl", "head", "-n", "1", "then", "put", "-q", "end{print NR}", DisplayName = "a list of records")]
    public async Task Run_HeadIsDone_NoRecordOfTheCommandIsLostAsMlr(string file, params string[] arguments)
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddFile("records", string.Concat(Enumerable.Repeat("a=1\n", 5_000)))
            .AddFile("list.json", "[" + string.Concat(Enumerable.Repeat("{\"a\":1},\n", 4_999)) + "{\"a\":1}]\n");
        string copy = OperatingSystem.IsWindows() ? @"C:\Windows\System32\findstr.exe a" : "cat";

        await MillerComparer.AssertBothCountEveryRecordAsync(this.TestContext, files, PlatformShell, 5_000, ["--prepipe", copy, .. arguments, file]);
    }

    [TestMethod]
    [DataRow("4500\n", true)]
    [DataRow("500\n", true)]
    [DataRow("5000\n", false)]
    [DataRow("4501\n", false)]
    [DataRow("0\n", false)]
    [DataRow("5500\n", false)]
    [DataRow("4500", false)]
    [DataRow("4500\n4500\n", false)]
    [DataRow("", false)]
    public void IsPartOf_OnlyASmallerCountOfWholeBatches_IsTrue(string output, bool expected) =>
        Assert.AreEqual(expected, MillerComparer.IsPartOf(5_000, output));

    /// <summary>A caller of the .NET API gives a reader of its own, which reaches the command whether or not the command reads all of it.</summary>
    [TestMethod]
    [DataRow("--prepipe", "sort", 1, "a=1\n")]
    [DataRow("--prepipex", "sort", 1, "a=1\n")]
    [DataRow("--prepipe", "echo a=2", 500_000, "a=2\n")]
    public void Run_ReaderOfTheCallersOwn_IsTheCommandsStandardInput(string flag, string command, int lines, string expected)
    {
        using StringReader input = new(string.Concat(Enumerable.Repeat("a=1\n", lines)));
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new MillerCommand().Run(new SnipInvocation([flag, command, "cat"], input, output, error, this.TestContext.CancellationToken));

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output.ToString().ReplaceLineEndings("\n"), error.ToString()));
    }

    /// <summary>The command has the file itself, not a pipe: these read part of it, and what is left depends on that.</summary>
    [TestMethod]
    public async Task Run_CommandReadsTheFileTwice_BehavesAsMlr() =>
        await this.AssertStartsNothingElseAsync(["--prepipe", OperatingSystem.IsWindows() ? "set /p x= & more" : "head -n 1; cat", "cat", "p"]);

    [TestMethod]
    [DataRow("join", "-j", "a", "-f", "left.csv", "right.csv")]
    [DataRow("join", "-s", "-j", "a", "-f", "left.csv", "right.csv")]
    [DataRow("join", "--gzin", "-j", "a", "-f", "left.csv", "right.csv")]
    [DataRow("join", "-j", "a", "-f", "nosuch", "right.csv")]
    public async Task Run_JoinsLeftFile_IsReadThroughTheMainCommandAsMlr(params string[] chain)
    {
        await this.AssertStartsNothingElseAsync(["--icsv", "--ojson", "--prepipe", "sort", .. chain]);

        // With -s, mlr runs both files' commands at once, and which one complains first changes from run to run (14 to 11 of 25 on Windows).
        // The shell's complaint about "sort <" does not name the file, so it is the same in either order.
        string command = chain.Contains("-s") ? "sort <" : "sort";
        await this.AssertStartsNothingElseAsync(["--icsv", "--ojson", "--prepipex", command, .. chain]);
    }

    [TestMethod]
    [DataRow("--prepipe", Payload)]
    [DataRow("--prepipex", Payload)]
    public async Task Run_JoinsOwnPrepipe_IsIgnoredAsMlr(string flag, string command) =>
        await this.AssertStartsNothingElseAsync(["--icsv", "--ojson", "join", flag, command, "-j", "a", "-f", "left.csv", "right.csv"]);

    [TestMethod]
    [DataRow("--prepipe", "cat", "p")]
    [DataRow("--prepipex", "cat", "p")]
    [DataRow("--prepipe", "cat", "nosuch")]
    [DataRow("--prepipex", "cat", "a&b")]
    [DataRow("--prepipe", "cat")]
    [DataRow("--prepipe", "join", "-j", "a", "-f", "p", "p")]
    [DataRow("--prepipex", "join", "-j", "a", "-f", "p", "p")]
    public async Task Run_CommandsDisabled_StartsNothingAsMlr(string flag, params string[] chain)
    {
        Dictionary<string, string?> noShell = new(PlatformShell) { ["MLR_NO_SHELL"] = "1" };
        foreach ((ProcessResult result, int startedCommands) in new[]
        {
            await this.RunAsync(PlatformShell, "a=1\n", ["--no-shell", flag, Payload, .. chain]),
            await this.RunAsync(noShell, "a=1\n", [flag, Payload, .. chain]),
        })
        {
            Assert.AreEqual((1, 0), (result.ExitCode, startedCommands), Encoding.UTF8.GetString(result.StandardError.Span));
        }
    }

    [TestMethod]
    [DataRow("prepipe.mlrrc", 1)]
    [DataRow("prepipex.mlrrc", 1)]
    [DataRow("gunzip.mlrrc", 0)]
    public async Task Run_Mlrrc_NamesNoCommandOfItsOwnAsMlr(string mlrrc, int exitCode)
    {
        (ProcessResult result, int startedCommands) = await this.RunAsync(new Dictionary<string, string?>(PlatformShell) { ["MLRRC"] = mlrrc }, string.Empty, ["cat", "gz"]);

        Assert.AreEqual((exitCode, 0), (result.ExitCode, startedCommands));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("cmd.exe")]
    [DataRow(@"C:\nosuch\cmd.exe")]
    public async Task Run_ShellThatIsNotFound_IsMlrsError(string comspec)
    {
        ProcessResult result = (await this.RunAsync(new Dictionary<string, string?>(PlatformShell) { ["COMSPEC"] = comspec }, string.Empty, ["--prepipe", "sort", "cat", "p"])).Result;

        Assert.AreEqual(1, result.ExitCode);
    }

    /// <summary>mlr would run a <c>cmd.exe</c> of the current directory when <c>COMSPEC</c> is only that name. snip runs none (ADR-0321), and <c>sh</c> is looked for in <c>PATH</c> alone.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("cmd.exe", null)]
    [DataRow(null, "UCRT64")]
    public async Task Run_ShellInTheCurrentDirectory_IsNotRunBySnip(string? comspec, string? msystem)
    {
        await RunSnipInFolderAsync(async (folder, start) =>
        {
            // A harmless program that says it ran.
            string planted = Path.Combine(Environment.SystemDirectory, "whoami.exe");
            File.Copy(planted, Path.Combine(folder, "cmd.exe"));
            File.Copy(planted, Path.Combine(folder, "sh.exe"));
            start.Environment["MSYSTEM"] = msystem;
            start.Environment["PATH"] = Environment.SystemDirectory;
            if (comspec is not null)
            {
                start.Environment["COMSPEC"] = comspec;
            }

            (int exitCode, string output, string error, _) = await this.RunSnipAsync(start, ["--inidx", "--ojson", "--prepipe", "echo a", "put", "$b = sub(system(\"echo c\"), \"\\r\", \"\")", "p"]);

            // system() takes COMSPEC from PATH as Go does, and refuses it when the current directory has one too.
            Assert.AreEqual(comspec is null ? 0 : 1, exitCode, error);
            Assert.AreEqual(comspec is null ? "[\n{\n  \"1\": \"a\",\n  \"b\": \"c\"\n}\n]\n" : string.Empty, output.ReplaceLineEndings("\n"));
        });
    }

    /// <summary>
    /// Commands that write for ever, that never read a large input, or that fill standard error: snip ends, and nothing it started is left.
    /// mlr leaves some of these running, so only snip is run. The first time Windows loads snip's libraries after a build, that alone can take over
    /// a minute, so a run that is not judged loads them first, and the time counts from the command's own start.
    /// The commands make few writes, and no loop runs the file's name as a program: on a busy computer cmd.exe alone took a minute for 3,000 lines,
    /// each a write of its own (BL-913).
    /// </summary>
    [TestMethod]
    [DataRow("--prepipe", "for /L %i in (0,0,1) do @echo a=1", "while :; do echo a=1; done", DisplayName = "writes for ever")]
    [DataRow("--prepipex", "(for /L %i in (0,0,1) do @echo a=1) & rem", "while :; do echo a=1; done; :", DisplayName = "writes for ever, name on the command line")]
    [DataRow("--prepipe", "(for /L %i in (1,1,20) do @echo a=1) & ping -n 60 127.0.0.1 >nul", "i=0; while [ $i -lt 20 ]; do echo a=1; i=$((i+1)); done; sleep 60; :", DisplayName = "goes on without writing")]
    [DataRow("--prepipe", "type messages 1>&2 & echo a=1", "cat messages >&2; echo a=1", DisplayName = "fills standard error")]
    [DataRow("--prepipe", "echo a=1", "echo a=1", DisplayName = "never reads its input")]
    public Task Run_CommandThatDoesNotEndByItself_IsStopped(string flag, string windowsCommand, string unixCommand) =>
        this.AssertIsStoppedAsync(flag, OperatingSystem.IsWindows() ? windowsCommand : unixCommand, "large");

    /// <summary>mlr reads the second command without end. snip leaves each command some time after <c>head</c> is done (ADR-0451).</summary>
    [TestMethod]
    public Task Run_TwoCommandsWriteForEver_AreBothStopped() =>
        this.AssertIsStoppedAsync("--prepipe", OperatingSystem.IsWindows() ? "for /L %i in (0,0,1) do @echo a=1" : "while :; do echo a=1; done", "large", "large");

    /// <summary>mlr leaves such a command running. No command of <c>cmd.exe</c> closes its output and goes on.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public Task Run_CommandGoesOnAfterItClosedItsOutput_IsStopped() => this.AssertIsStoppedAsync("--prepipe", "echo a=1; exec >&-; sleep 600; :", "large");

    private async Task AssertIsStoppedAsync(string flag, string platformCommand, params string[] files)
    {
        await RunSnipInFolderAsync(async (folder, start) =>
        {
            await File.WriteAllTextAsync(Path.Combine(folder, "large"), string.Concat(Enumerable.Repeat("b=2\n", 500_000)), this.TestContext.CancellationToken);
            string messages = string.Concat(Enumerable.Repeat("a long line on standard error\n", 10_000));
            await File.WriteAllTextAsync(Path.Combine(folder, "messages"), messages, this.TestContext.CancellationToken);

            try
            {
                await this.RunSnipAsync(start, ["--prepipe", "echo a=1", "head", "-n", "1", "p"]);
            }
            catch (OperationCanceledException) when (!this.TestContext.CancellationToken.IsCancellationRequested)
            {
                // The libraries loaded so far load quickly in the run below, which has the same limit and is judged.
            }

            start.ArgumentList.Clear();

            // The record reads no input and writes nothing to the command's output or standard error.
            string started = Path.Combine(folder, "started.txt");
            string command = (OperatingSystem.IsWindows() ? "echo x> started.txt& " : "echo x > started.txt; ") + platformCommand;
            (int ExitCode, string Output, string Error, DateTime Ended) run;
            try
            {
                run = await this.RunSnipAsync(start, ["--records-per-batch", "10", flag, command, "head", "-n", "1", .. files]);
            }
            catch (OperationCanceledException) when (!this.TestContext.CancellationToken.IsCancellationRequested)
            {
                Assert.Fail(File.Exists(started)
                    ? $"The command started at {File.GetLastWriteTimeUtc(started):HH:mm:ss.fff} UTC, but at {DateTime.UtcNow:HH:mm:ss.fff} snip or something it started still ran."
                    : "snip was stopped at its time limit before it had started the command.");
                throw;
            }

            // A program left running would hold standard error open, and RunSnipAsync reads it to its end.
            Assert.AreEqual((0, "a=1\n"), (run.ExitCode, run.Output.TrimEnd() + "\n"));
            Assert.IsTrue(!command.Contains("messages", StringComparison.Ordinal) || run.Error.ReplaceLineEndings("\n").Contains(messages, StringComparison.Ordinal), "The command did not fill standard error.");
            Assert.IsTrue(File.Exists(started), "snip ended, but the command never recorded its start.");
            Assert.IsLessThan(TimeSpan.FromSeconds(45), run.Ended - File.GetLastWriteTimeUtc(started), "From the command's start to the end of snip and of everything it started.");
        });
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Run_NamesOnlyUnixHas_AreReadAsMlr()
    {
        string[] names = ["n\n" + "echo x", "q\"z", "a|b", "a<b>c", "*", "back\\slash", "$HOME"];
        FixtureTreeBuilder files = Files();
        foreach (string name in names)
        {
            files.AddFile(name, "a=1\n");
        }

        foreach (string flag in new[] { "--prepipe", "--prepipex" })
        {
            foreach (string name in names)
            {
                (ProcessResult result, _) = await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(this.TestContext, files, PlatformShell, string.Empty, flag, "cat", "cat", name);
                Assert.AreEqual("a=1\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
            }
        }
    }

    /// <summary>A name that is not UTF-8 reaches a .NET program changed, so snip refuses the command line, which mlr runs; it runs nothing (ADR-0468).</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    public async Task Run_NameThatIsNotUtf8_RunsNothing()
    {
        await RunSnipInFolderAsync(async (folder, start) =>
        {
            string snip = start.FileName;
            start.FileName = "/bin/sh";
            const string MakeAndRead = "n=$(printf \"\\377'; echo x>> started.txt; '\"); echo a=1 > \"$n\"; \"$1\" data --prepipe cat cat \"$n\"; \"$1\" data --prepipex cat cat \"$n\"; rm -- \"$n\"";
            (_, string output, string error, _) = await this.RunAsync(start, ["-c", MakeAndRead, "sh", snip]);

            Assert.AreEqual(string.Empty, output);
            Assert.AreNotEqual(string.Empty, error);
            Assert.IsFalse(File.Exists(Path.Combine(folder, "started.txt")));
        });
    }

    private static FixtureTreeBuilder Files()
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddDirectory("dir")
            .AddFile("gz", Gzipped)
            .AddFile("dashed", "p\n-d\n-e x\n")
            .AddFile("left.csv", "a,b\n1,x\n2,y\n")
            .AddFile("right.csv", "a,c\n1,p\n2,q\n")
            .AddFile("prepipe.mlrrc", "prepipe " + Payload + "\n")
            .AddFile("prepipex.mlrrc", "--prepipex " + Payload + "\n")
            .AddFile("gunzip.mlrrc", "prepipe-gunzip\n");
        foreach (string name in new[] { "p", "sp ace", "it's a", "pct%PATH%", "a&b", "x!y^z", "-d", "-e x", "$(echo x)`echo x`;echo x" })
        {
            files.AddFile(name, "a=1\na=2\n");
        }

        return files;
    }

    private static byte[] Gzip(string text)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Fastest))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        return compressed.ToArray();
    }

    private static async Task RunSnipInFolderAsync(Func<string, ProcessStartInfo, Task> run)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-prepipe-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "p"), "a=1\n");
            ProcessStartInfo start = new(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip"))
            {
                WorkingDirectory = folder.FullName,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.Environment["MLRRC"] = "__none__";
            start.Environment.Remove("MSYSTEM");
            start.Environment.Remove("MLR_NO_SHELL");
            await run(folder.FullName, start);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private Task<(int ExitCode, string Output, string Error, DateTime Ended)> RunSnipAsync(ProcessStartInfo start, string[] arguments) => this.RunAsync(start, ["data", .. arguments]);

    private async Task<(int ExitCode, string Output, string Error, DateTime Ended)> RunAsync(ProcessStartInfo start, string[] arguments)
    {
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        try
        {
            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync(this.TestContext.CancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(this.TestContext.CancellationToken);
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(this.TestContext.CancellationToken);
            limit.CancelAfter(TimeSpan.FromSeconds(90));
            await process.WaitForExitAsync(limit.Token);
            return (process.ExitCode, await output.WaitAsync(limit.Token), await error.WaitAsync(limit.Token), DateTime.UtcNow);
        }
        catch
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    private async Task AssertStartsNothingElseAsync(string[] arguments) =>
        Assert.AreEqual(0, (await this.RunAsync(PlatformShell, string.Empty, arguments)).StartedCommands);

    private Task<(ProcessResult Result, int StartedCommands)> RunAsync(Dictionary<string, string?> environment, string standardInput, string[] arguments) =>
        MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(this.TestContext, Files(), environment, standardInput, arguments);
}
