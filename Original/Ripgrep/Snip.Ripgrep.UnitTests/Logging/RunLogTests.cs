using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Ripgrep.Logging;

/// <summary>Pins what <c>--debug</c> and <c>--trace</c> tell of a run as a whole. The words were measured on rg 16.0.0 on Windows and on Linux.</summary>
[TestClass]
public sealed class RunLogTests : IDisposable
{
    private const string NoArguments = "no extra arguments found from configuration file";

    private static readonly string ConfigNotSet = LogLines.Of(
        "DEBUG", "rg::flags::config", "crates/core/flags/config.rs", 19, "RIPGREP_CONFIG_PATH environment variable is not set, therefore not reading any config file")
        + LogLines.Of("DEBUG", "rg::flags::parse", "crates/core/flags/parse.rs", 97, NoArguments);

    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private string WorkingDirectory => LogLines.Resolving(976, "read CWD from environment: " + fixture.Root);

    [TestMethod]
    public void Trace_OneFile_TellsEveryStep() =>
        Assert.AreEqual(
            new RunResult(
                0,
                "hello\n",
                ConfigNotSet + WorkingDirectory
                + LogLines.Resolving(1135, "number of paths given to search: 1")
                + LogLines.Resolving(1146, "is_one_file? true")
                + LogLines.Resolving(1466, "hyperlink format: \"\"")
                + LogLines.Resolving(192, "using 1 thread(s)")
                + LogLines.Of("TRACE", "rg::search", "crates/core/search.rs", 255, "src/sub/deep.txt: binary detection: BinaryDetection(Convert(0))")),
            fixture.Run("--trace hello src/sub/deep.txt"));

    [TestMethod]
    [DataRow("-a hello src/sub", "None")]
    [DataRow("hello src/sub", "Quit(0)")]
    [DataRow("--binary hello src/sub", "Convert(0)")]
    public void Trace_WalkedFile_TellsWhatANulByteDoes(string arguments, string detection) =>
        StringAssert.Contains(fixture.Run("--trace " + arguments).Error, RipgrepFixture.Native("src/sub").Replace('\\', '/') + Path.DirectorySeparatorChar + $"deep.txt: binary detection: BinaryDetection({detection})\n");

    [TestMethod]
    [DataRow("--trace --debug")]
    [DataRow("--debug --debug")]
    [DataRow("--debug --no-messages --no-ignore-messages")]
    public void Debug_LastOption_Decides(string options) =>
        Assert.AreEqual(fixture.Run("--debug hello src -j1"), fixture.Run(options + " hello src -j1"));

    [TestMethod]
    [DataRow("--debug --trace hello -j1")]
    [DataRow("--debug --trace -c hello -j1")]
    [DataRow("--debug --trace --files -j1")]
    [DataRow("--debug --trace --type-list")]
    [DataRow("--debug --trace --generate man")]
    [DataRow("--debug --trace --version")]
    [DataRow("--debug --trace -h")]
    public void Trace_StandardOutputAndExitCode_AreAsWithoutIt(string arguments)
    {
        RunResult plain = fixture.Run(arguments.Replace("--debug --trace ", string.Empty, StringComparison.Ordinal));
        RunResult traced = fixture.Run(arguments);

        Assert.AreEqual((plain.ExitCode, plain.Output), (traced.ExitCode, traced.Output));
        Assert.AreEqual(string.Empty, plain.Error);
        Assert.AreEqual(!arguments.Contains("--version", StringComparison.Ordinal) && !arguments.Contains("-h", StringComparison.Ordinal), traced.Error.Length > 0);
    }

    [TestMethod]
    [DataRow("", false, "", 1174, "heuristic chose to search ./", "Standard")]
    [DataRow("-c", true, "", 1177, "heuristic chose to search stdin", "Count")]
    [DataRow("-c -o", true, "", 1177, "heuristic chose to search stdin", "CountMatches")]
    [DataRow("--json", false, "", 1174, "heuristic chose to search ./", "JSON")]
    [DataRow("-f -", true, ", stdin_consumed=true", 1174, "heuristic chose to search ./", "Standard")]
    public void Debug_WithoutAPath_TellsWhatWasChosen(string options, bool hasInput, string consumed, int line, string chosen, string mode)
    {
        string[] arguments = ["--debug", .. options.Split(' ', StringSplitOptions.RemoveEmptyEntries), .. consumed.Length > 0 ? Array.Empty<string>() : ["hello"]];
        fixture.Environment = fixture.Environment with { InputIsReadable = _ => hasInput };

        string log = fixture.Run(arguments, "hello\n").Error;

        string heuristic = $"using heuristics to determine whether to read from stdin or search ./ (is_readable_stdin={(hasInput ? "true" : "false")}, stdin_consumed={(consumed.Length > 0 ? "true" : "false")}, mode=Search({mode}))";
        StringAssert.Contains(log, LogLines.Resolving(1135, "number of paths given to search: 0") + LogLines.Resolving(1164, heuristic) + LogLines.Resolving(line, chosen));
    }

    [TestMethod]
    public void Debug_FilesWithoutAPath_HasItsOwnMode() => StringAssert.Contains(fixture.Run("--files --debug").Error, "stdin_consumed=false, mode=Files)\n");

    [TestMethod]
    [DataRow("-j7", null, "using thread count 7 from CLI", 177, 7)]
    [DataRow("-j0", "5", "using thread count 5 from RIPGREP_THREADS environment variable", 180, 5)]
    [DataRow("-j1000", null, "using thread count 1000 from CLI", 177, 1000)]
    [DataRow("-j0", null, "using default thread count heuristic: 4 threads", 187, 4)]
    public void Trace_Threads_TellsWhatGaveTheNumber(string option, string? variable, string message, int line, int threads)
    {
        if (variable is not null)
        {
            fixture.Variables["RIPGREP_THREADS"] = variable;
        }

        string expected = LogLines.Resolving(192, $"using {threads} thread(s)");
        StringAssert.EndsWith(fixture.Run($"--trace -m0 {option} hello src").Error, LogLines.Resolving(line, message, "TRACE") + expected);
        StringAssert.EndsWith(fixture.Run($"--trace --type-list {option}").Error, LogLines.Resolving(line, message, "TRACE") + expected);
    }

    [TestMethod]
    [DataRow("--type-list")]
    [DataRow("--generate man")]
    public void Run_BadThreadsVariableWithoutASearch_IsAnError(string arguments)
    {
        fixture.Variables["RIPGREP_THREADS"] = "x";

        Assert.AreEqual(new RunResult(2, string.Empty, "rg: invalid RIPGREP_THREADS value: \"x\": invalid digit found in string\n"), fixture.Run(arguments));
    }

    [TestMethod]
    [DataRow("default", false, "file://{host}{path}")]
    [DataRow("default", true, "file://{path}")]
    [DataRow("x:{{//{path}:{line}:{column}{wslprefix}", false, "x:{//{path}:{line}:{column}{wslprefix}")]
    public void Debug_HyperlinkFormat_IsShownResolved(string format, bool isWindows, string shown)
    {
        fixture.Environment = fixture.Environment with { IsWindows = isWindows };

        StringAssert.Contains(fixture.Run(["--debug", "--hyperlink-format", format, "hello", "src"]).Error, $": hyperlink format: \"{shown}\"\n");
    }

    [TestMethod]
    public void Debug_NoConfig_SaysSo()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "rc";

        StringAssert.StartsWith(fixture.Run("--debug --no-config hello src").Error, LogLines.Of("DEBUG", "rg::flags::parse", "crates/core/flags/parse.rs", 89, "not reading config files because --no-config is present") + WorkingDirectory);
    }

    [TestMethod]
    public void Debug_ConfigFile_TellsItsArguments()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "rc";
        fixture.Write("rc", "# x\n--smart-case\n-g=!q\"*\n");
        string loaded = LogLines.Of("DEBUG", "rg::flags::config", "crates/core/flags/config.rs", 47, "rc: arguments loaded from config file: [\"--smart-case\", \"-g=!q\\\"*\"]");
        StringAssert.StartsWith(fixture.Run("--debug hello src").Error, loaded + WorkingDirectory);

        fixture.Write("rc", "# x\n");
        string empty = LogLines.Of("DEBUG", "rg::flags::config", "crates/core/flags/config.rs", 47, "rc: arguments loaded from config file: []");
        StringAssert.StartsWith(fixture.Run("--debug hello src").Error, empty + LogLines.Of("DEBUG", "rg::flags::parse", "crates/core/flags/parse.rs", 97, NoArguments) + WorkingDirectory);
    }

    [TestMethod]
    [DataRow("--debug", "using 1 thread(s)", false)]
    [DataRow("--trace", "BinaryDetection", true)]
    public void Run_OptionOnlyInTheConfigFile_TellsNothingOfTheConfigFile(string option, string shown, bool isTraced)
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "rc";
        fixture.Write("rc", option + "\n");

        string log = fixture.Run("hello src/main.rs").Error;

        StringAssert.StartsWith(log, WorkingDirectory);
        StringAssert.Contains(log, shown);
        Assert.AreEqual(isTraced, log.Contains("TRACE", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Debug_NoPattern_IsFoundAfterTheFirstMessages()
    {
        const string Error = "rg: ripgrep requires at least one pattern to execute a search\n";

        Assert.AreEqual(new RunResult(2, string.Empty, ConfigNotSet + WorkingDirectory + Error), fixture.Run("--debug"));
        Assert.AreEqual(new RunResult(2, string.Empty, Error), fixture.Run("-i"));
    }

    [TestMethod]
    public void Run_NoPatternAndNoConfigFile_ReportsBoth()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = "nosuch";
        string missing = $"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: nosuch: {RipgrepFixture.NotFound}\n";
        const string Error = "rg: ripgrep requires at least one pattern to execute a search\n";

        Assert.AreEqual(missing + Error, fixture.Run("-i").Error);
        Assert.AreEqual(Error, fixture.Run("--no-messages").Error);
    }

    [TestMethod]
    public void Run_BadPatternAndBadIgnoreFile_AreReportedInRgsOrder()
    {
        fixture.Write("extra", "{x\n");

        StringAssert.StartsWith(fixture.Run("-j1 --ignore-file extra (a src").Error, "rg: extra: line 1: ");
        StringAssert.StartsWith(fixture.Run("-j2 --ignore-file extra (a src").Error, "rg: regex parse error:");
    }

    [TestMethod]
    public void Trace_SeveralThreads_WritesEachLineWhole()
    {
        for (int index = 0; index < 200; index++)
        {
            fixture.Write($"many/{index % 10}/f{index}", index % 2 == 0 ? "hello\n" : "hel\0lo\n");
            fixture.Write($"many/{index % 10}/.h{index}", "hello\n");
        }

        using RecordingWriter error = new();
        using StringWriter output = new();
        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(["--trace", "-j8", "hello", "many"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.IsTrue(error.Writes.TrueForAll(write => write.StartsWith("rg: ", StringComparison.Ordinal) && write.IndexOf('\n', StringComparison.Ordinal) == write.Length - 1));
        Assert.HasCount(200, error.Writes.FindAll(write => write.EndsWith("Ignore(IgnoreMatch(Hidden))\n", StringComparison.Ordinal)));
        Assert.HasCount(200, error.Writes.FindAll(write => write.Contains("binary detection", StringComparison.Ordinal)));
        Assert.HasCount(100, error.Writes.FindAll(write => write.EndsWith("found binary data at offset 3\n", StringComparison.Ordinal)));
        Assert.HasCount(100, output.ToString().TrimEnd('\n').Split('\n'));
    }

    [TestMethod]
    public void Debug_MissingDecompressor_IsNamed()
    {
        fixture.Environment = fixture.Environment with { Programs = new(isWindows: true, string.Empty, _ => false) };
        string missing = LogLines.Of("DEBUG", "grep_cli::decompress", "crates/cli/src/decompress.rs", 615, "zstd: could not find executable in PATH");

        StringAssert.Contains(fixture.Run("-z --debug hello src/main.rs").Error, missing + missing);
        Assert.AreEqual(string.Empty, fixture.Run("-z hello src/main.rs").Error);
    }

    /// <summary>Keeps each write apart, so that a line written in pieces shows.</summary>
    private sealed class RecordingWriter : TextWriter
    {
        public List<string> Writes { get; } = [];

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value) => Writes.Add(value.ToString());

        public override void Write(string? value) => Writes.Add(value ?? string.Empty);
    }
}
