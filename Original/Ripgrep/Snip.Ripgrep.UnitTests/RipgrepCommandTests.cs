using System.Security.Cryptography;
using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Ripgrep;

[TestClass]
public sealed class RipgrepCommandTests : IDisposable
{
    private const string NothingSearched =
        "rg: No files were searched, which means ripgrep probably applied a filter you didn't expect.\nRunning with --debug will show why files are being skipped.\n";

    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        RipgrepCommand command = new();

        Assert.AreEqual("search", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("ripgrep", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/BurntSushi/ripgrep"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_DescribesTheOptionsThePatternsRefusedAndTheExitCodes()
    {
        string help = new RipgrepCommand().AiHelp;

        StringAssert.StartsWith(help, "## snip search (ripgrep 16.0.0)");
        foreach (string option in new[] { "`-g`, `--glob <glob>`", "`-t`, `--type <type>`", "`--files`", "`--sort`", "`--json`", "`-uu`", "`-j`, `--threads <n>`", "`--type-list`", "`--color never|auto|always|ansi`", "`--colors <type>:<attribute>:<value>`", "`--hyperlink-format <format>`", "`--hostname-bin <command>`" })
        {
            StringAssert.Contains(help, option);
        }

        Assert.IsFalse(help.Contains("not yet ported", StringComparison.OrdinalIgnoreCase));
        StringAssert.Contains(help, "`--regex-size-limit <size>`");
        StringAssert.Contains(help, "Exit codes:");
    }

    [TestMethod]
    public void Run_WithTheRealMachine_PrintsTheVersion()
    {
        using StringWriter output = new();

        int exitCode = new RipgrepCommand().Run(new SnipInvocation(["--no-config", "-V"], TextReader.Null, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("ripgrep 16.0.0 (rev 669cb4c755)\n", output.ToString());
    }

    [TestMethod]
    public void Run_PatternThatMatches_PrintsTheLinesAndExits0()
    {
        RunResult sorted = fixture.Run("hello --sort path");
        RunResult parallel = fixture.Run("hello");

        string expected = RipgrepFixture.Native("docs/readme.md:hello again hello\nsrc/main.rs:    println!(\"hello\");\nsrc/sub/deep.txt:hello\n");
        Assert.AreEqual(new RunResult(0, expected, string.Empty), sorted);
        Assert.AreEqual(0, parallel.ExitCode);
        Assert.AreEqual(expected.TrimEnd('\n'), parallel.SortedOutput);
    }

    [TestMethod]
    public void Run_PatternThatMatchesNothing_PrintsNothingAndExits1() =>
        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run("zzz"));

    [TestMethod]
    public void Run_OnePathMissing_PrintsTheMatchesAndTheErrorAndExits2()
    {
        RunResult result = fixture.Run("hello src nosuch");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(RipgrepFixture.Native("src/main.rs:    println!(\"hello\");\nsrc/sub/deep.txt:hello"), result.SortedOutput);
        Assert.AreEqual($"rg: nosuch: {RipgrepFixture.NotFound}\n", result.Error);
    }

    [TestMethod]
    public void Run_OnlyPathMissing_WordsTheErrorAsOneThreadDoes()
    {
        RunResult result = fixture.Run("hello nosuch");

        Assert.AreEqual(new RunResult(2, string.Empty, $"rg: nosuch: IO error for operation on nosuch: {RipgrepFixture.NotFound}\n"), result);
        Assert.AreEqual(new RunResult(2, string.Empty, string.Empty), fixture.Run("--no-messages hello nosuch"));
    }

    [TestMethod]
    [DataRow("--files --sort path", "bin.dat|docs/readme.md|src/main.rs|src/sub/deep.txt")]
    [DataRow("--files -u --sort path", "bin.dat|docs/readme.md|ignored/skip.rs|src/main.rs|src/sub/deep.txt")]
    [DataRow("--files -uu -g !.git --sort path", ".gitignore|.hid.rs|.hidden/s.rs|bin.dat|docs/readme.md|ignored/skip.rs|src/main.rs|src/sub/deep.txt")]
    [DataRow("--files --hidden --sort path", ".gitignore|.hid.rs|.hidden/s.rs|bin.dat|docs/readme.md|src/main.rs|src/sub/deep.txt")]
    [DataRow("--files -g *.rs --sort path", ".hid.rs|src/main.rs")]
    [DataRow("--files -G src --sort path", "bin.dat|docs/readme.md")]
    [DataRow("--files -t rust --sort path", ".hid.rs|src/main.rs")]
    [DataRow("--files -T rust --sort path", "bin.dat|docs/readme.md|src/sub/deep.txt")]
    [DataRow("--files --max-depth 1 --sort path", "bin.dat")]
    [DataRow("--files --max-filesize 7 --sort path", "bin.dat|src/sub/deep.txt")]
    [DataRow("--files --sortr path", "src/sub/deep.txt|src/main.rs|docs/readme.md|bin.dat")]
    [DataRow("--files --no-ignore-vcs docs ignored --sort path", "docs/readme.md|ignored/skip.rs")]
    public void Run_Files_ListsTheFilesRgSelects(string arguments, string expected)
    {
        RunResult result = fixture.Run(arguments);

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native(expected.Replace('|', '\n')) + "\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("--files -g zzz", 1, "")]
    [DataRow("--files -q", 0, "")]
    public void Run_Files_ExitCodeTellsWhetherThereAreAny(string arguments, int exitCode, string output) =>
        Assert.AreEqual(new RunResult(exitCode, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-u hello --sort path", "docs/readme.md:hello again hello|ignored/skip.rs:hello skip|src/main.rs:    println!(\"hello\");|src/sub/deep.txt:hello")]
    [DataRow("-uu hello --sort path", ".hid.rs:hello rs|.hidden/s.rs:secret hello|docs/readme.md:hello again hello|ignored/skip.rs:hello skip|src/main.rs:    println!(\"hello\");|src/sub/deep.txt:hello")]
    [DataRow("-uuu --no-hidden --no-binary hel --sort path", "docs/readme.md:hello again hello|ignored/skip.rs:hello skip|src/main.rs:    println!(\"hello\");|src/sub/deep.txt:hello")]
    [DataRow("-uuu --no-hidden hel --sort path", "bin.dat: binary file matches (found \"\\0\" byte around offset 3)|docs/readme.md:hello again hello|ignored/skip.rs:hello skip|src/main.rs:    println!(\"hello\");|src/sub/deep.txt:hello")]
    [DataRow("-g *.rs hello --sort path", ".hid.rs:hello rs|src/main.rs:    println!(\"hello\");")]
    [DataRow("hello .hidden", ".hidden/s.rs:secret hello")]
    [DataRow("-c hello docs", "docs/readme.md:1")]
    public void Run_Search_ReadsTheFilesRgSelects(string arguments, string expected)
    {
        RunResult result = fixture.Run(arguments);

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native(expected.Replace('|', '\n')) + "\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow("-g zzz hello")]
    [DataRow("--max-filesize 1 hello")]
    public void Run_NoFileLeftToSearch_SaysSoAndExits2(string arguments) =>
        Assert.AreEqual(new RunResult(2, string.Empty, NothingSearched), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-m 0 hello")]
    [DataRow("-f .hidden/none hello --no-messages")]
    public void Run_NothingCanMatch_Exits1WithoutSearching(string arguments)
    {
        fixture.Write(".hidden/none", string.Empty);

        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run(arguments));
    }

    [TestMethod]
    [DataRow("-f none -v -c", "docs/readme.md:3\n")]
    public void Run_NoPatternsInverted_MatchesEveryLine(string arguments, string expected)
    {
        fixture.Write("none", string.Empty);

        Assert.AreEqual(new RunResult(0, RipgrepFixture.Native(expected), string.Empty), fixture.Run(arguments + " docs"));
    }

    [TestMethod]
    public void Run_Quiet_StopsAtTheFirstFileAndIgnoresErrors()
    {
        Assert.AreEqual(0, fixture.Run("-q hello --sort path src nosuch").ExitCode);
        Assert.AreEqual(0, fixture.Run("-q hello src nosuch docs -j1").ExitCode);
        Assert.AreEqual(1, fixture.Run("-q zzz").ExitCode);
        Assert.AreEqual(0, fixture.Run("-q --files-without-match hello").ExitCode);
    }

    [TestMethod]
    public void Run_TypeList_PrintsTheTypes()
    {
        RunResult result = fixture.Run("--type-list");

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(result.Output, "ada: *.adb, *.ads\n");
        Assert.HasCount(231 + 1, result.Output.Split('\n'));
    }

    [TestMethod]
    public void Run_TypeListAfterChanges_AppliesThemInOrder()
    {
        RunResult result = fixture.Run("--type-clear rust --type-add rust:*.rsx --type-list");

        StringAssert.Contains(result.Output, "\nrust: *.rsx\n");
    }

    [TestMethod]
    public void Run_TypeListWithEveryTypeCleared_Exits1()
    {
        string[] names = [.. fixture.Run("--type-list").Output.TrimEnd('\n').Split('\n').Select(line => "--type-clear=" + line.Split(':')[0])];

        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), fixture.Run([.. names, "--type-list"]));
    }

    [TestMethod]
    [DataRow("-t nosuch hello", "rg: unrecognized file type: nosuch\n")]
    [DataRow("--type-add bad hello", "rg: invalid definition (format is type:glob, e.g., html:*.html)\n")]
    [DataRow("-g a[b hello", "rg: error parsing glob 'a[b': unclosed character class; missing ']'\n")]
    [DataRow("-E foo", "rg: error parsing flag -E: grep config error: unknown encoding: foo\n")]
    [DataRow("-E foo --version", "rg: error parsing flag -E: grep config error: unknown encoding: foo\n")]
    [DataRow("-E foo -E utf-8 --debug x", "rg: error parsing flag -E: grep config error: unknown encoding: foo\n")]
    [DataRow("-E foo x", "rg: error parsing flag -E: grep config error: unknown encoding: foo\n")]
    [DataRow("--encoding foo x", "rg: error parsing flag --encoding: grep config error: unknown encoding: foo\n")]
    public void Run_WrongCommandLine_PrintsWhyAndExits2(string arguments, string error) =>
        Assert.AreEqual(new RunResult(2, string.Empty, error), fixture.Run(arguments));

    [TestMethod]
    public void Run_UnknownFlag_PrintsTheParsersErrorAndExits2()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "nosuch";

        RunResult result = fixture.Run("--no-such-flag");

        Assert.AreEqual(new RunResult(2, string.Empty, "rg: unrecognized flag --no-such-flag\n"), result);
        Assert.AreEqual(string.Empty, fixture.Run("--version").Error);
    }

    [TestMethod]
    public void Run_ConfigFile_IsReadFirstAndAMissingOneIsReported()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "config";
        fixture.Write("config", "--fixed-strings\n");
        RunResult read = fixture.Run("hel.o src");

        fixture.Variables["RIPGREP_CONFIG_PATH"] = "nosuch";
        RunResult missing = fixture.Run("-c hello docs");
        RunResult silent = fixture.Run("--no-messages -c hello docs");

        Assert.AreEqual(new RunResult(1, string.Empty, string.Empty), read);
        Assert.AreEqual(0, missing.ExitCode);
        Assert.AreEqual($"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: nosuch: {RipgrepFixture.NotFound}\n", missing.Error);
        Assert.AreEqual(string.Empty, silent.Error);
    }

    // The config file is read before the command line, so any of the two there wins over one in the file.
    [TestMethod]
    [DataRow("", "-x -w", true)]
    [DataRow("", "-w -x", false)]
    [DataRow("", "-xw", true)]
    [DataRow("", "-wx", false)]
    [DataRow("", "-x -w -x", false)]
    [DataRow("", "--line-regexp --word-regexp", true)]
    [DataRow("", "--word-regexp --line-regexp", false)]
    [DataRow("", "-P -x -w", true)]
    [DataRow("", "-P -w -x", false)]
    [DataRow("-x\n-w\n", "--color=never", true)]
    [DataRow("-w\n-x\n", "--color=never", false)]
    [DataRow("-x\n", "-w", true)]
    [DataRow("-w\n", "-x", false)]
    public void Run_WordAndLineRegexp_FollowsTheLastOne(string config, string arguments, bool finds)
    {
        fixture.Write("words.txt", "word word\n");
        fixture.Write("config", config);
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "config";

        RunResult result = fixture.Run(arguments + " -c word words.txt");

        Assert.AreEqual(finds ? new RunResult(0, "1\n", string.Empty) : new RunResult(1, string.Empty, string.Empty), result);
    }

    [TestMethod]
    [DataRow("-V", "ripgrep 16.0.0")]
    [DataRow("--version", "ripgrep 16.0.0")]
    [DataRow("-h", "ripgrep 16.0.0")]
    [DataRow("--help", "ripgrep 16.0.0")]
    [DataRow("--pcre2-version", "PCRE2 10.45 is available")]
    [DataRow("--generate man", ".TH RG 1")]
    [DataRow("--generate complete-bash", "_rg()")]
    [DataRow("--generate complete-zsh", "#compdef rg")]
    [DataRow("--generate complete-fish", "# Usage")]
    [DataRow("--generate complete-powershell", "using namespace")]
    [DataRow("--generate complete-nushell", "def \"nu-complete rg color\"")]
    public void Run_TextOfRgsOwn_IsPrinted(string arguments, string expected)
    {
        RunResult result = fixture.Run(arguments);

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.Contains(result.Output[..Math.Min(400, result.Output.Length)], expected);
        Assert.IsFalse(result.Output.Contains('\u240D', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_GenerateNushell_PrintsTheBinarysTextWithLineFeedsOnly(bool isWindows)
    {
        fixture.Environment = fixture.Environment with { IsWindows = isWindows };

        string script = fixture.Run("--generate complete-nushell").Output;

        Assert.AreEqual("419DCEF98FB14E735D23400DAFE4445F12E600A1004FBA72A8F2368EC3AAADA5", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(script))));
    }

    [TestMethod]
    public void Run_Help_EndsLinesAsTheMachinesBinaryDoes()
    {
        fixture.Environment = fixture.Environment with { IsWindows = true };
        string windows = fixture.Run("-h").Output;
        fixture.Environment = fixture.Environment with { IsWindows = false };
        string elsewhere = fixture.Run("-h").Output;

        StringAssert.StartsWith(windows, "ripgrep 16.0.0 (rev 669cb4c755)\r\n");
        StringAssert.StartsWith(elsewhere, "ripgrep 16.0.0 (rev 669cb4c755)\n");
        Assert.AreEqual(windows.Replace("\r", string.Empty, StringComparison.Ordinal), elsewhere);
    }

    [TestMethod]
    [DataRow("hello --sort path")]
    [DataRow("--files")]
    public void Run_ReaderOfThePipeIsGone_EndsQuietly(string arguments)
    {
        using StreamWriter output = new(new ClosedPipe());
        using StringWriter error = new();

        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(arguments.Split(' '), TextReader.Null, output, error, CancellationToken.None));

        Assert.AreNotEqual(2, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Run_Cancelled_StopsTheWalk()
    {
        SnipInvocation invocation = new(["hello"], TextReader.Null, TextWriter.Null, TextWriter.Null, new CancellationToken(canceled: true));

        Assert.Throws<OperationCanceledException>(() => new RipgrepCommand(() => fixture.Environment).Run(invocation));
    }

    [TestMethod]
    public void Run_CancelledWithALongListOfPlainTexts_StopsBeforeStandardInputIsRead()
    {
        // The walk, which heeds the cancellation itself, does not visit standard input.
        string[] arguments = [.. Enumerable.Range(0, 1000).Select(number => $"-eword{number}"), "-F", "-"];
        SnipInvocation invocation = new(arguments, new StringReader("word1\n"), TextWriter.Null, TextWriter.Null, new CancellationToken(canceled: true));

        Assert.Throws<OperationCanceledException>(() => new RipgrepCommand(() => fixture.Environment).Run(invocation));
    }

    /// <summary>A pipe whose reader has gone away.</summary>
    private sealed class ClosedPipe : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) => throw new IOException("The pipe is being closed.");

        public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("The pipe is being closed.");
    }
}
