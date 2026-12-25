using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Ripgrep.Searching;

namespace Snip.Ripgrep;

/// <summary>
/// What a path with control characters does at a terminal: nothing, as U+FFFD takes their place there, and only there. Standard output is as
/// rg 16.0.0 was measured; in messages rg leaves some paths as they are (ADR-0452).
/// </summary>
[TestClass]
public sealed class RipgrepControlCharacterTests : IDisposable
{
    // Windows allows these in a name, but no C0 control.
    private const string Name = "c1\u009b31m\u007f";
    private const string ShownName = "c1\uFFFD31m\uFFFD";

    // In a name that no file has, all of them can be asked for everywhere.
    private const string Missing = "gone\u001b[2J\n\t\u007f\u009bz";
    private const string ShownMissing = "gone\uFFFD[2J\uFFFD\uFFFD\uFFFD\uFFFDz";

    private readonly RipgrepFixture fixture = new() { Variables = { ["NO_COLOR"] = "1" } };

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("NAME\n1:hit \u001b[31m\n", "-H hit NAME")]
    [DataRow("NAME:1:hit \u001b[31m\n", "-Hn --no-heading hit NAME")]
    [DataRow("NAME:1:1:hit \u001b[31m\n", "--vimgrep hit NAME")]
    [DataRow("NAME\n1:1:hit \u001b[31m\n", "--column -H hit NAME")]
    [DataRow("NAME\01:hit \u001b[31m\n", "-H0n --no-heading hit NAME")]
    [DataRow("NAME\n", "-l hit NAME")]
    [DataRow("NAME\0", "-l0 hit NAME")]
    [DataRow("NAME\n", "--files-without-match nothing NAME")]
    [DataRow("NAME:1\n", "-c -H hit NAME")]
    [DataRow("NAME:1\n", "--count-matches -H hit NAME")]
    [DataRow("NAME\n", "--files NAME")]
    [DataRow("NAME\0", "--files -0 NAME")]
    [DataRow("d+NAME\n", "--files --path-separator + d")]
    [DataRow("bNAME: binary file matches (found \"\\0\" byte around offset 3)\n", "-H hit bNAME")]
    public void Run_NameWithControls_IsReplacedOnlyWhenOutputIsATerminal(string expected, string arguments)
    {
        Write();
        foreach (bool isTerminal in new[] { true, false })
        {
            // Without a heading at a pipe, unless one is asked for. Standard error is the opposite each time: it has no say.
            string[] heading = expected.StartsWith("NAME\n1:", StringComparison.Ordinal) ? ["--heading", "-n"] : [];
            RunResult result = Run(isTerminal, !isTerminal, [.. heading, .. arguments.Split(' ')]);

            Assert.AreEqual(new RunResult(0, Named(expected, isTerminal), string.Empty), result);
        }
    }

    [TestMethod]
    public void Run_StatsAtATerminal_CountsTheBytesPrintedForThePath()
    {
        Write();

        // "c1", "31m", two of three bytes, a line feed and "1:hit ESC[31m" with its own.
        StringAssert.Contains(Run(true, false, "--stats", "-H", "hit", Name).Output, "\n24 bytes printed\n");
    }

    [TestMethod]
    [DataRow("--color=always")]
    [DataRow("--pretty")]
    public void Run_ColourIntoAPipe_KeepsTheName(string colour)
    {
        Write();

        StringAssert.Contains(Run(false, true, colour, "-H", "hit", Name).Output, Name);
    }

    [TestMethod]
    public void Run_JsonAtATerminal_KeepsTheName()
    {
        Write();

        StringAssert.Contains(Run(true, true, "--json", "hit", Name).Output, "{\"path\":{\"text\":\"" + Name + "\"}");
    }

    [TestMethod]
    public void Run_HyperlinkAtATerminal_PercentEncodesTheAddressAndReplacesTheName()
    {
        Write();
        string output = Run(true, false, "--color=always", "--hyperlink-format=file://{path}", "-l", "hit", Name).Output;

        StringAssert.Contains(output, "c1%C2%9B31m%7F\u001b\\");
        StringAssert.Contains(output, ShownName);
        Assert.IsFalse(output.Contains(Name, StringComparison.Ordinal));
    }

    [TestMethod]
    public void RenderLine_EveryKindOfControl_IsReplacedAtATerminal()
    {
        using MemoryStream shown = new(PathText.RenderLine(Missing, new StandardPrinterOptions { ToTerminal = true }));
        using StreamReader reader = new(shown);

        Assert.AreEqual(ShownMissing + "\n", reader.ReadToEnd());
    }

    [TestMethod]
    [DataRow("rg: NAME: REASON\n", "-j2 hit NAME src")]
    [DataRow("rg: NAME: IO error for operation on NAME: REASON\n", "-j1 hit NAME src")]
    [DataRow("rg: NAME: REASON\n", "-f NAME src")]
    [DataRow("rg: NAME: REASON\n", "--in NAME hit")]
    [DataRow("rg: unrecognized flag --NAME\n", "--NAME")]
    [DataRow("rg: unrecognized file type: NAME\n", "-t NAME hit")]
    [DataRow("rg: error parsing glob 'NAME[': unclosed character class; missing ']'\n", "-g NAME[ hit src")]
    public void Run_MessageWithAPath_ReplacesControlsOnlyWhenErrorIsATerminal(string expected, string arguments)
    {
        string text = expected.Replace("REASON", Reason, StringComparison.Ordinal);
        foreach (bool isTerminal in new[] { true, false })
        {
            string[] given = [.. arguments.Split(' ').Select(argument => argument.Replace("NAME", Missing, StringComparison.Ordinal))];
            RunResult result = Run(!isTerminal, isTerminal, given);

            Assert.AreEqual(text.Replace("NAME", isTerminal ? ShownMissing : Missing, StringComparison.Ordinal), result.Error);
        }
    }

    [TestMethod]
    public void Run_IgnoreFileThatIsMissing_ReplacesControlsInItsPath() =>
        StringAssert.StartsWith(Run(false, true, "--ignore-file", Missing, "hello", "src").Error, $"rg: {ShownMissing}: ");

    [TestMethod]
    public void Run_PathSeparatorOfSeveralBytes_KeepsRgsLineOfAdvice()
    {
        string error = Run(false, true, "--path-separator", "a\nb", "hit").Error;

        Assert.AreEqual(
            "rg: error parsing flag --path-separator: A path separator must be exactly one byte, but the given separator is 3 bytes: a\uFFFDb\n"
            + "In some shells on Windows '/' is automatically expanded. Use '//' instead.\n",
            error);
    }

    [TestMethod]
    public void Run_RefusedPattern_KeepsTheLinesOfTheMessage()
    {
        string error = Run(false, true, "a\u001b(", "src").Error;

        StringAssert.StartsWith(error, "rg: regex parse error:\n");
        StringAssert.Contains(error, "a\uFFFD(");
        Assert.IsFalse(error.Contains('\u001b', StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_MissingConfigFile_ReplacesControlsOfItsPath()
    {
        fixture.Variables["RIPGREP_CONFIG_PATH"] = Missing;

        StringAssert.StartsWith(Run(false, true, "hello", "src").Error, $"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: {ShownMissing}: ");
    }

    [TestMethod]
    public void Run_TraceOfAName_ReplacesControlsOnlyWhenErrorIsATerminal()
    {
        Write();

        StringAssert.Contains(Run(false, true, "--trace", "hit", Name).Error, $": {ShownName}: binary detection: ");
        StringAssert.Contains(Run(true, false, "--trace", "hit", Name).Error, $": {Name}: binary detection: ");
    }

    [TestMethod]
    public void Run_IgnoreFilesWithSeveralProblems_KeepsALineForEach()
    {
        fixture.Write("ig" + Name, "[z-a]\n[y-b]\n");
        string path = "ig" + ShownName;

        Assert.AreEqual(
            $"rg: {path}: line 1: error parsing glob '[z-a]': invalid range; 'z' > 'a'\n{path}: line 2: error parsing glob '[y-b]': invalid range; 'y' > 'b'\n",
            Run(false, true, "--ignore-file", "ig" + Name, "hello", "src/sub/deep.txt").Error);
    }

    [TestMethod]
    public void Run_PreprocessorThatFails_ReplacesControlsInThePathAndInItsErrorsButKeepsTheirLines()
    {
        Write();
        string program = Path.Join(fixture.Root, "pre");
        fixture.Environment = fixture.Environment with { ProgramStarter = new FailingStarter("bad \u001b[31m\n" + Name + "\n") };

        string error = Run(false, true, "--pre", program, "hit", Name).Error;

        StringAssert.StartsWith(error, $"rg: {ShownName}: preprocessor command failed: '");
        StringAssert.Contains(error, $"-\nbad \uFFFD[31m\n{ShownName}\n-");
        Assert.IsFalse(error.Contains('\u001b', StringComparison.Ordinal));
    }

    // Only Linux and macOS allow C0 controls in a name.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_NameWithALineFeed_StaysOnOneLineAtATerminal()
    {
        fixture.Write("d/" + Missing, "hit\n");

        Assert.AreEqual($"d/{ShownMissing}\n1:hit\n", Run(true, false, "hit", "d").Output);
        Assert.AreEqual($"d/{Missing}:hit\n", Run(false, true, "hit", "d").Output);
    }

    // As the .NET API and the MCP server run it: with writers of their own, whatever the process's own streams are.
    [TestMethod]
    public void Run_WithWritersOfTheCaller_KeepsEveryCharacter()
    {
        Write();
        RipgrepEnvironment real = RipgrepEnvironment.ForThisMachine();
        fixture.Environment = fixture.Environment with { OutputIsTerminal = real.OutputIsTerminal, ErrorIsTerminal = real.ErrorIsTerminal };

        RunResult result = fixture.Run(["-j1", "-l", "hit", Name, Missing]);

        Assert.AreEqual(new RunResult(2, Name + "\n", $"rg: {Missing}: IO error for operation on {Missing}: {Reason}\n"), result);
    }

    // Windows refuses a line feed in a path before it looks for the file.
    private static string Reason => OperatingSystem.IsWindows()
        ? "The filename, directory name, or volume label syntax is incorrect. (os error 123)"
        : RipgrepFixture.NotFound;

    private static string Named(string text, bool isShown) => text.Replace("NAME", isShown ? ShownName : Name, StringComparison.Ordinal);

    private void Write()
    {
        fixture.Write(Name, System.Text.Encoding.UTF8.GetBytes("hit \u001b[31m\n"));
        fixture.Write("d/" + Name, "x\n");
        fixture.Write("b" + Name, "hit\0\n");
    }

    private RunResult Run(bool outputIsTerminal, bool errorIsTerminal, params string[] arguments)
    {
        fixture.Environment = fixture.Environment with { OutputIsTerminal = _ => outputIsTerminal, ErrorIsTerminal = _ => errorIsTerminal };
        return fixture.Run([.. arguments.Select(argument => Named(argument, isShown: false))]);
    }

    /// <summary>Starts a program that writes nothing but an error and fails.</summary>
    private sealed class FailingStarter(string standardError) : IChildProcessStarter
    {
        public IChildProcess Start(ChildProcessCommand command) => new FailedProcess(standardError);
    }

    private sealed class FailedProcess(string standardError) : IChildProcess
    {
        public Stream StandardOutput { get; } = new MemoryStream();

        public byte[] ReadStandardError() => System.Text.Encoding.UTF8.GetBytes(standardError);

        public int CloseOutputAndWaitForExit() => 1;

        public void Dispose() => StandardOutput.Dispose();
    }
}
