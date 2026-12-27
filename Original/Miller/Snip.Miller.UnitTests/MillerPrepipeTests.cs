using System.Collections;
using System.Text;
using Snip.Cancellation;
using Snip.Miller.Options;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// <c>--prepipe</c> and <c>--prepipex</c> through <c>snip data</c>, with commands that are never run. Every expectation was measured
/// from the pinned mlr 6.24.0; <c>MillerPrepipeDifferentialTests</c> runs real commands.
/// </summary>
[TestClass]
public sealed class MillerPrepipeTests
{
    private const string Disabled = "mlr: --prepipe/--prepipex are disabled by --no-shell / MLR_NO_SHELL\n";

    private static readonly string[] JoinFiles = ["join", "-j", "a", "-f", "left.csv", "in.csv"];

    /// <summary>The file is the command's standard input, so nothing in its name reaches a shell.</summary>
    [TestMethod]
    [DataRow("p")]
    [DataRow("sp ace")]
    [DataRow("'; echo x'")]
    [DataRow("$(echo x)`echo x`;|&%PATH%^!\"\n")]
    [DataRow("-p")]
    [DataRow("p.gz")]
    [DataRow("p.zst")]
    [DataRow("file://p")]
    [DataRow("http://p")]
    public void Run_Prepipe_GivesTheFileAsStandardInputAndKeepsItsNameOffTheCommandLine(string fileName)
    {
        FakeMillerSystem system = SystemWith(fileName, "a=1\n");

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c -d", "--from", fileName, "cat");

        Assert.AreEqual((0, "a=1\n", string.Empty), result);
        Assert.AreEqual("c -d", system.StartedPrograms.Single());
        Assert.AreEqual(fileName, system.CommandInputs.Single());
    }

    [TestMethod]
    [DataRow("p", "'p'")]
    [DataRow("sp ace", "'sp ace'")]
    [DataRow("'; echo x'", @"''\''; echo x'\'''")]
    [DataRow("$(echo x)`echo x`;|&%PATH%^!\"\n", "'$(echo x)`echo x`;|&%PATH%^!\"\n'")]
    [DataRow("-p", "'./-p'")]
    [DataRow("-'p", @"'./-'\''p'")]
    [DataRow("./-p", "'./-p'")]
    [DataRow(@"back\slash", @"'back\slash'")]
    [DataRow("http://p", "'http://p'")]
    public void Run_PrepipexUnderSh_NamesTheFileInSingleQuotes(string fileName, string quoted) => AssertNamesFileAs(fileName, quoted, shellIsCmd: false);

    [TestMethod]
    [DataRow("p", "\"p\"")]
    [DataRow("sp ace", "\"sp ace\"")]
    [DataRow("'; echo x'", "\"'; echo x'\"")]
    [DataRow("(p);,=", "\"(p);,=\"")]
    [DataRow("-p", "\".\\-p\"")]
    public void Run_PrepipexUnderCmd_NamesTheFileInDoubleQuotes(string fileName, string quoted) => AssertNamesFileAs(fileName, quoted, shellIsCmd: true);

    [TestMethod]
    [DataRow("%", "\"%\"")]
    [DataRow("a!", "\"a!\"")]
    [DataRow("a&b", "\"a&b\"")]
    [DataRow("a|b", "\"a|b\"")]
    [DataRow("<a", "\"<a\"")]
    [DataRow("a>", "\"a>\"")]
    [DataRow("a^b", "\"a^b\"")]
    [DataRow("q\"x\n", "\"q\\\"x\\n\"")]
    public void Run_PrepipexUnderCmdWithACharacterItActsOn_StartsNothing(string fileName, string quotedAsGoDoes)
    {
        FakeMillerSystem system = SystemWith(fileName, "a=1\n");
        system.ShellIsCmd = true;

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, "--prepipex", "c", "--from", fileName, "cat");

        Assert.AreEqual(
            (1, string.Empty, $"mlr: filename {quotedAsGoDoes} contains one of the characters %!&|<>^\", which can't be passed safely to cmd.exe with --prepipex\n"),
            result);
        Assert.IsEmpty(system.StartedPrograms);
    }

    [TestMethod]
    [DataRow(new[] { "--prepipe", "c" }, "c", "p")]
    [DataRow(new[] { "--prepipex", "c" }, "c 'p'", null)]
    [DataRow(new[] { "--prepipex", "x", "--prepipe", "c" }, "c", "p")]
    [DataRow(new[] { "--prepipe", "x", "--prepipex", "c" }, "c 'p'", null)]
    [DataRow(new[] { "--prepipe-gunzip" }, "gunzip", "p")]
    [DataRow(new[] { "--prepipe-zcat" }, "zcat", "p")]
    [DataRow(new[] { "--prepipe-zstdcat" }, "zstdcat", "p")]
    [DataRow(new[] { "--prepipe-bz2" }, "bz2", "p")]
    [DataRow(new[] { "--prepipe", "c", "--gzin" }, "c", "p")]
    [DataRow(new[] { "--zin", "--prepipe", "c" }, "c", "p")]
    [DataRow(new[] { "--prepipe", "c", "--zstdin" }, "c", "p")]
    public void Run_PrepipeFlags_TheLastSaysTheCommandAndNoOtherDecompressionIsDone(string[] flags, string command, string? inputFile)
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");
        if (inputFile is null)
        {
            system.RunCommand = (_, _) => Bytes("a=1\n");
        }

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, [.. flags, "cat", "p"]);

        Assert.AreEqual((0, "a=1\n", string.Empty), result);
        Assert.AreEqual(command, system.StartedPrograms.Single());
        Assert.AreEqual(inputFile, system.CommandInputs.Single());
    }

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public void Run_EmptyCommand_IsNoPrepipe(string flag)
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");

        Assert.AreEqual((0, "a=1\n", string.Empty), FakeMillerSystem.RunWith(system, string.Empty, flag, string.Empty, "cat", "p"));
        Assert.IsEmpty(system.StartedPrograms);
    }

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public void Run_StandardInput_IsTheCommandsOwn(string flag)
    {
        FakeMillerSystem system = new();

        Assert.AreEqual((0, "a=1\n", string.Empty), FakeMillerSystem.RunWith(system, "a=1\n", flag, "c", "cat"));
        Assert.AreEqual("c", system.StartedPrograms.Single());
        Assert.IsNull(system.CommandInputs.Single());
    }

    [TestMethod]
    public void Run_NoInput_StartsNothing()
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(system, string.Empty, "-n", "--prepipe", "c", "cat", "p"));
        Assert.IsEmpty(system.StartedPrograms);
    }

    [TestMethod]
    public void Run_MissingFile_IsReportedAfterTheOtherInputs()
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");

        Assert.AreEqual(
            (1, "a=1\n", "mlr: open nosuch: The system cannot find the file specified.\n"),
            FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c", "cat", "nosuch", "p"));
        Assert.HasCount(1, system.StartedPrograms);
    }

    [TestMethod]
    public void Run_CommandWritesNothing_GivesNoRecords()
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");
        system.RunCommand = (_, _) => Bytes(string.Empty);

        Assert.AreEqual((0, string.Empty, string.Empty), FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c", "cat", "p"));
    }

    /// <summary>
    /// It is read 10,000 records on after the batch that <c>head</c> needs, as a file is, and is stopped. The clock stands
    /// still, since a busy computer may need longer for them than the time a command is given.
    /// </summary>
    [TestMethod]
    [DataRow("dkvp", "a=1\n", "a=1\n")]
    [DataRow("nidx", "x\n", "1=x\n")]
    [DataRow("json", "{\"a\":1}\n", "a=1\n")]
    public void Run_CommandWritesForEver_IsStoppedAsAFileIs(string format, string text, string expected)
    {
        FakeMillerSystem system = SystemWith("p", string.Empty);
        system.Clock = new ManualTimerClock();
        EndlessOutput endless = new(text);
        system.RunCommand = (_, _) => endless;

        (int ExitCode, string Output, string Error) result =
            FakeMillerSystem.RunWith(system, string.Empty, "-i", format, "--records-per-batch", "10", "--prepipe", "c", "head", "-n", "1", "then", "put", "end{print NR}", "p");

        Assert.AreEqual((0, expected + "10010\n", string.Empty), result);
        Assert.IsTrue(endless.IsDisposed);
    }

    /// <summary>mlr reads the second command's output whole, and so never ends here. snip leaves it when the time is up (ADR-0451).</summary>
    [TestMethod]
    [DataRow(new string[0], "a=1\n", DisplayName = "dkvp")]
    [DataRow(new[] { "--ijsonl", "--odkvp" }, "{\"a\":1}\n", DisplayName = "json lines")]
    public void Run_SecondCommandWritesForEverToo_IsStoppedWhenTheTimeIsUp(string[] format, string text)
    {
        FakeMillerSystem system = SystemWith("p", string.Empty);
        ManualTimerClock clock = new();
        system.Clock = clock;
        EndlessOutput first = new(text);
        EndlessOutput second = new(text) { ReadsBeforeTheTimeIsUp = 50, OnTimeUp = clock.GoOff };
        Queue<EndlessOutput> outputs = new([first, second]);
        system.RunCommand = (_, _) => outputs.Dequeue();

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, [.. format, "--prepipe", "c", "head", "-n", "1", "p", "p"]);

        Assert.AreEqual((0, "a=1\n", string.Empty), result);
        Assert.IsTrue(first.IsDisposed && second.IsDisposed);
    }

    /// <summary>No part of a record that the command had begun to write is read as one, and it is no error.</summary>
    [TestMethod]
    [DataRow("dkvp", "a=1\na=2\na=", "2")]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n{\"a\":", "2")]
    [DataRow("csv", "a\n1\n2\n\"3", "2")]
    [DataRow("tsv", "a\n1\n2\n3", "2")]
    [DataRow("nidx", "1\n2\n3", "2")]
    public void Run_CommandFallsSilentAfterWhatHeadNeeds_IsStoppedWhenTheTimeIsUp(string format, string text, string records)
    {
        FakeMillerSystem system = SystemWith("p", string.Empty);
        ManualTimerClock clock = new();
        system.Clock = clock;
        using SilentAfter silent = new(text, clock.GoOff);
        system.RunCommand = (_, _) => silent;

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(
            system, string.Empty, "-i", format, "--records-per-batch", "1", "--prepipe", "c", "head", "-n", "1", "then", "put", "-q", "end{print NR}", "p");

        Assert.AreEqual((0, records + "\n", string.Empty), result);
        Assert.IsTrue(silent.IsDisposed);
    }

    /// <summary>mlr gave 5000 in each of 100 runs of the first on Windows, and of 60 of the second.</summary>
    [TestMethod]
    [DataRow(new[] { "put", "-q", "@c+=1;emit $*;end{print @c}", "then", "head", "-n", "1", "then", "put", "-q", "false" }, "", "a=1\n", "", DisplayName = "put counts before head")]
    [DataRow(new[] { "--ijson", "--ojsonl", "head", "-n", "1", "then", "put", "-q", "end{print NR}" }, "[", "{\"a\":1},\n", "{\"a\":1}]\n", DisplayName = "a list of records")]
    public void Run_HeadIsDone_NoRecordOfTheCommandIsLost(string[] arguments, string start, string line, string end)
    {
        int lines = end.Length == 0 ? 5_000 : 4_999;
        FakeMillerSystem system = SystemWith("p", start + string.Concat(Enumerable.Repeat(line, lines)) + end);

        Assert.AreEqual((0, "5000\n", string.Empty), FakeMillerSystem.RunWith(system, string.Empty, ["--prepipe", "c", .. arguments, "p"]));
    }

    [TestMethod]
    [DataRow("500")]
    [DataRow("2")]
    public void Run_HeadIsDone_CommandIsReadPastTheEndOfItsBatch(string recordsPerBatch)
    {
        FakeMillerSystem system = SystemWith("p", "a=1\na=2\na=3\n");

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(
            system, string.Empty, "--records-per-batch", recordsPerBatch, "--prepipe", "c", "head", "-n", "1", "then", "put", "-q", "print \"a=\".$a; end{print \"n=\".NR}", "p");

        Assert.AreEqual((0, "a=1\nn=3\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_VerbFails_StopsTheCommand()
    {
        FakeMillerSystem system = SystemWith("p", string.Empty);
        EndlessOutput endless = new("a=1\n");
        system.RunCommand = (_, _) => endless;

        Assert.AreEqual(1, FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c", "put", "$b = asserting_null($a)", "p").ExitCode);
        Assert.IsTrue(endless.IsDisposed);
    }

    [TestMethod]
    public void Run_RunFailsWhileJoinReadsItsLeftFile_StopsTheCommand()
    {
        FakeMillerSystem system = JoinSystem();
        EndlessOutput endless = new("a=1\na=2\n");
        system.Files.Files["right"] = "a=1\n";
        system.RunCommand = (_, input) => system.CommandInputs[^1] == "left" ? endless : input;
        system.Files.Files["left"] = string.Empty;

        FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c", "join", "-s", "-j", "a", "-f", "left", "then", "put", "$b = asserting_null($a)", "right");

        Assert.IsTrue(endless.IsDisposed);
    }

    /// <summary>What <c>head</c> ignores ends the main input at a batch's end, never join's left file.</summary>
    [TestMethod]
    public void Run_JoinsLeftFileIsLongerThanABatch_IsReadToItsEnd()
    {
        FakeMillerSystem system = JoinSystem();
        string left = string.Concat(Enumerable.Range(1, 1001).Select(number => $"a=1,b={number}\n"));
        system.Files.Files["left"] = left;
        system.Files.Files["right"] = "a=1\n";

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, "--prepipe", "c", "join", "-j", "a", "-f", "left", "right");

        Assert.AreEqual((0, left, string.Empty), result);
    }

    [TestMethod]
    public void Run_Join_ReadsItsLeftFileThroughTheMainCommand()
    {
        FakeMillerSystem system = JoinSystem();

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, ["--csv", "--prepipe", "c", .. JoinFiles]);

        Assert.AreEqual((0, "a,z,b\n1,left,2\n", string.Empty), result);
        Assert.AreSequenceEqual(new[] { "c", "c" }, system.StartedPrograms);
        Assert.AreSequenceEqual(new[] { "left.csv", "in.csv" }, system.CommandInputs.Order(StringComparer.Ordinal).Reverse().ToArray());
    }

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public void Run_JoinsOwnPrepipe_IsIgnored(string flag)
    {
        FakeMillerSystem system = JoinSystem();

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, ["--csv", "join", flag, "c", .. JoinFiles[1..]]);

        Assert.AreEqual((0, "a,z,b\n1,left,2\n", string.Empty), result);
        Assert.IsEmpty(system.StartedPrograms);
    }

    [TestMethod]
    [DataRow("--prepipe", "--no-shell")]
    [DataRow("--prepipex", "--no-shell")]
    [DataRow("--prepipe", null)]
    [DataRow("--prepipex", null)]
    public void Run_CommandsDisabled_StartsNothingForMainInputOrJoinsLeftFile(string flag, string? noShell)
    {
        string[] disabled = noShell is null ? [] : [noShell];
        foreach (string[] chain in new[] { ["cat", "in.csv"], JoinFiles, ["cat"], ["cat", "nosuch"] })
        {
            FakeMillerSystem system = JoinSystem();
            if (noShell is null)
            {
                system.Variables["MLR_NO_SHELL"] = "1";
            }

            Assert.AreEqual((1, string.Empty, Disabled), FakeMillerSystem.RunWith(system, "a\n1\n", ["--csv", .. disabled, flag, "c", .. chain]));
            Assert.IsEmpty(system.StartedPrograms);
            Assert.IsEmpty(system.Files.OpenedInputs);
        }
    }

    [TestMethod]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    public void Run_SideEffectsRefused_StartsNothingForMainInputOrJoinsLeftFile(string flag)
    {
        foreach (string[] chain in new[] { ["cat", "in.csv"], JoinFiles, ["cat"] })
        {
            FakeMillerSystem system = JoinSystem();
            using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

            (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, "a\n1\n", ["--csv", flag, "c", .. chain]);

            Assert.AreEqual((1, string.Empty), (exitCode, output));
            StringAssert.StartsWith(error, "mlr: ");
            Assert.IsEmpty(system.StartedPrograms);
        }
    }

    /// <summary>The class that starts real commands asks too, for the main input and join's left file, and before it opens the file.</summary>
    [TestMethod]
    public void Run_SideEffectsRefusedWithRealProcesses_LeavesNothingBehind()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-miller-prepipe-");
        try
        {
            string marker = Path.Combine(directory.FullName, "marker");
            using CancellableCalls calls = new(CancellationToken.None);
            MillerProcesses processes = new(new MillerRunEnvironment(new Hashtable(), OperatingSystem.IsWindows()), _ => throw new AssertFailedException("It opened the file."), calls);
            using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

            foreach (string? inputFile in new[] { "in.csv", null })
            {
                Assert.ThrowsExactly<SideEffectRefusedException>(() => processes.StartReading($"echo x> \"{marker}\"", inputFile, TextReader.Null));
            }

            Assert.IsFalse(File.Exists(marker));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    [DataRow("prepipe c\n", false)]
    [DataRow("--prepipex c\n", false)]
    [DataRow("prepipe-gunzip\n", true)]
    public void Run_Mlrrc_NamesNoCommandOfItsOwn(string mlrrc, bool starts)
    {
        FakeMillerSystem system = SystemWith("p", "a=1\n");
        system.Variables["MLRRC"] = "rc";
        system.Files.Files["rc"] = mlrrc;

        int exitCode = FakeMillerSystem.RunWith(system, string.Empty, "cat", "p").ExitCode;

        Assert.AreEqual(starts ? 0 : 1, exitCode);
        Assert.HasCount(starts ? 1 : 0, system.StartedPrograms);
    }

    [TestMethod]
    public void CommandRefusingProcesses_ShellIsCmd_IsTheSystems()
    {
        Assert.IsFalse(new CommandRefusingProcesses(new FakeMillerSystem()).ShellIsCmd);
        Assert.IsTrue(new CommandRefusingProcesses(new FakeMillerSystem { ShellIsCmd = true }).ShellIsCmd);
    }

    private static void AssertNamesFileAs(string fileName, string quoted, bool shellIsCmd)
    {
        FakeMillerSystem system = SystemWith(fileName, string.Empty);
        system.ShellIsCmd = shellIsCmd;
        system.RunCommand = (_, _) => Bytes("a=1\n");

        (int ExitCode, string Output, string Error) result = FakeMillerSystem.RunWith(system, string.Empty, "--prepipex", "c -d", "--from", fileName, "cat");

        Assert.AreEqual((0, "a=1\n", string.Empty), result);
        Assert.AreEqual("c -d " + quoted, system.StartedPrograms.Single());
        Assert.IsNull(system.CommandInputs.Single());
    }

    /// <summary>A system with one file.</summary>
    private static FakeMillerSystem SystemWith(string fileName, string text)
    {
        FakeMillerSystem system = new();
        system.Files.Files[fileName] = text;
        return system;
    }

    private static FakeMillerSystem JoinSystem()
    {
        FakeMillerSystem system = new();
        system.Files.Files["left.csv"] = "a,z\n1,left\n";
        return system;
    }

    private static MemoryStream Bytes(string text) => new(Encoding.UTF8.GetBytes(text));

    /// <summary>What a command such as <c>yes</c> writes.</summary>
    private sealed class EndlessOutput(string text) : MemoryStream
    {
        private const int MostAskedFor = 10_000;

        /// <summary>A pipe gives several lines at a time.</summary>
        private readonly byte[] lines = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat(text, 20)));
        private int reads;

        public bool IsDisposed { get; private set; }

        /// <summary>Gets how many reads come before <see cref="OnTimeUp"/> is called.</summary>
        public int ReadsBeforeTheTimeIsUp { get; init; } = MostAskedFor;

        public Action OnTimeUp { get; init; } = () => { };

        public override int Read(byte[] buffer, int offset, int count) => this.Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            Assert.IsLessThan(MostAskedFor, this.reads++, "The command is read without end.");
            if (this.reads == this.ReadsBeforeTheTimeIsUp)
            {
                this.OnTimeUp();
            }

            this.lines.CopyTo(buffer);
            return this.lines.Length;
        }

        protected override void Dispose(bool disposing)
        {
            this.IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
