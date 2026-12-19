using static Snip.Jq.Options.JqOptionsTestSupport;

namespace Snip.Jq.Options;

/// <summary>
/// Pins jq-1.8.2's command line, each case measured with the pinned <c>jq.exe</c> on 2026-12-18 (Jq.md and this
/// task's Notes). Standard error is pinned with LF line endings; the Windows build's text mode adds the CR.
/// </summary>
[TestClass]
public sealed class JqCommandLineParserTests
{
    private const string Footer =
        "Use jq --help for help with command-line options,\n" +
        "or see the jq manpage, or online docs at https://jqlang.org\n";

    [TestMethod]
    public void Parse_NoArguments_RunsWithDefaultsAndNoProgram()
    {
        JqCommandLine commandLine = ParseRun();

        Assert.IsNull(commandLine.Program);
        Assert.IsEmpty(commandLine.InputFiles);
        Assert.IsTrue(commandLine.Pretty);
        Assert.AreEqual(2, commandLine.IndentWidth);
        Assert.IsFalse(commandLine.UseTab);
        Assert.IsNull(commandLine.LibraryPaths);
        Assert.AreEqual("{\"positional\":[],\"named\":{}}", Compact(commandLine.ToArgsValue()));
    }

    [TestMethod]
    public void Parse_ProgramAndFiles_FirstOperandIsTheProgramAndTheRestAreFiles()
    {
        JqCommandLine commandLine = ParseRun(".a", "x.json", "-", "y.json");

        Assert.AreEqual(".a", commandLine.Program);
        CollectionAssert.AreEqual(new[] { "x.json", "-", "y.json" }, commandLine.InputFiles.ToArray());
    }

    [TestMethod]
    [DataRow("-n", nameof(JqCommandLine.NullInput))]
    [DataRow("--null-input", nameof(JqCommandLine.NullInput))]
    [DataRow("-R", nameof(JqCommandLine.RawInput))]
    [DataRow("--raw-input", nameof(JqCommandLine.RawInput))]
    [DataRow("-s", nameof(JqCommandLine.Slurp))]
    [DataRow("--slurp", nameof(JqCommandLine.Slurp))]
    [DataRow("-r", nameof(JqCommandLine.RawOutput))]
    [DataRow("--raw-output", nameof(JqCommandLine.RawOutput))]
    [DataRow("-a", nameof(JqCommandLine.AsciiOutput))]
    [DataRow("--ascii-output", nameof(JqCommandLine.AsciiOutput))]
    [DataRow("-S", nameof(JqCommandLine.SortKeys))]
    [DataRow("--sort-keys", nameof(JqCommandLine.SortKeys))]
    [DataRow("-C", nameof(JqCommandLine.ColourOutput))]
    [DataRow("--color-output", nameof(JqCommandLine.ColourOutput))]
    [DataRow("-M", nameof(JqCommandLine.MonochromeOutput))]
    [DataRow("--monochrome-output", nameof(JqCommandLine.MonochromeOutput))]
    [DataRow("--unbuffered", nameof(JqCommandLine.Unbuffered))]
    [DataRow("--seq", nameof(JqCommandLine.Seq))]
    [DataRow("--stream", nameof(JqCommandLine.Stream))]
    [DataRow("-f", nameof(JqCommandLine.FromFile))]
    [DataRow("--from-file", nameof(JqCommandLine.FromFile))]
    [DataRow("-e", nameof(JqCommandLine.ExitStatus))]
    [DataRow("--exit-status", nameof(JqCommandLine.ExitStatus))]
    [DataRow("-b", nameof(JqCommandLine.Binary))]
    [DataRow("--binary", nameof(JqCommandLine.Binary))]
    [DataRow("--debug-dump-disasm", nameof(JqCommandLine.DumpDisassembly))]
    [DataRow("--debug-trace", nameof(JqCommandLine.DebugTrace))]
    [DataRow("--debug-trace=all", nameof(JqCommandLine.DebugTraceAll))]
    public void Parse_FlagOption_SetsItsFlag(string option, string property)
    {
        JqCommandLine commandLine = ParseRun(option, ".");

        Assert.IsTrue((bool)typeof(JqCommandLine).GetProperty(property)!.GetValue(commandLine)!);
        Assert.AreEqual(".", commandLine.Program);
    }

    [TestMethod]
    [DataRow("-j")]
    [DataRow("--join-output")]
    public void Parse_JoinOutput_ImpliesRawOutputWithoutLineFeeds(string option)
    {
        JqCommandLine commandLine = ParseRun(option);

        Assert.IsTrue(commandLine.RawOutput);
        Assert.IsTrue(commandLine.NoLineFeed);
        Assert.IsFalse(commandLine.NulAfterEachResult);
    }

    [TestMethod]
    public void Parse_RawOutput0_ImpliesRawOutputAndANulInsteadOfALineFeed()
    {
        JqCommandLine commandLine = ParseRun("--raw-output0");

        Assert.IsTrue(commandLine.RawOutput);
        Assert.IsTrue(commandLine.NoLineFeed);
        Assert.IsTrue(commandLine.NulAfterEachResult);
    }

    [TestMethod]
    public void Parse_StreamErrors_ImpliesStream()
    {
        JqCommandLine commandLine = ParseRun("--stream-errors");

        Assert.IsTrue(commandLine.Stream);
        Assert.IsTrue(commandLine.StreamErrors);
    }

    [TestMethod]
    [DataRow("-c")]
    [DataRow("--compact-output")]
    public void Parse_Compact_TurnsOffPrettyIndentAndTab(string option)
    {
        JqCommandLine commandLine = ParseRun("--tab", option);

        Assert.IsFalse(commandLine.Pretty);
        Assert.AreEqual(0, commandLine.IndentWidth);
        Assert.IsFalse(commandLine.UseTab);
    }

    [TestMethod]
    public void Parse_Tab_IndentsWithTabs()
    {
        JqCommandLine commandLine = ParseRun("-c", "--tab");

        Assert.IsTrue(commandLine.Pretty);
        Assert.IsTrue(commandLine.UseTab);
        Assert.AreEqual(0, commandLine.IndentWidth);
    }

    [TestMethod]
    [DataRow("0", 0)]
    [DataRow("3", 3)]
    [DataRow("+3", 3)]
    [DataRow("7", 7)]
    [DataRow("07", 7)]
    public void Parse_IndentInRange_IsPrettyWithThatWidth(string width, int expected)
    {
        JqCommandLine commandLine = ParseRun("--tab", "-c", "--indent", width, ".");

        Assert.IsTrue(commandLine.Pretty);
        Assert.IsFalse(commandLine.UseTab);
        Assert.AreEqual(expected, commandLine.IndentWidth);
        Assert.AreEqual(".", commandLine.Program);
    }

    [TestMethod]
    public void Parse_IndentMinusOne_IndentsWithTabs()
    {
        JqCommandLine commandLine = ParseRun("-c", "--indent", "-1");

        Assert.IsTrue(commandLine.Pretty);
        Assert.IsTrue(commandLine.UseTab);
        Assert.AreEqual(0, commandLine.IndentWidth);
    }

    [TestMethod]
    public void Parse_TabAfterIndent_ClearsTheWidth()
    {
        JqCommandLine commandLine = ParseRun("--indent", "3", "--tab");

        Assert.IsTrue(commandLine.UseTab);
        Assert.AreEqual(0, commandLine.IndentWidth);
    }

    [TestMethod]
    public void Parse_ShortOptionBundle_SetsEachLetter()
    {
        JqCommandLine commandLine = ParseRun("-abcSjMr", "-n", "\"é\"");

        Assert.IsTrue(commandLine.AsciiOutput);
        Assert.IsTrue(commandLine.Binary);
        Assert.IsFalse(commandLine.Pretty);
        Assert.IsTrue(commandLine.SortKeys);
        Assert.IsTrue(commandLine.NoLineFeed);
        Assert.IsTrue(commandLine.MonochromeOutput);
        Assert.IsTrue(commandLine.RawOutput);
        Assert.IsTrue(commandLine.NullInput);
        Assert.AreEqual("\"é\"", commandLine.Program);
    }

    [TestMethod]
    public void Parse_OptionsAfterTheProgramAndFiles_AreStillOptions()
    {
        JqCommandLine commandLine = ParseRun(".", "a.json", "-c", "b.json");

        Assert.IsFalse(commandLine.Pretty);
        CollectionAssert.AreEqual(new[] { "a.json", "b.json" }, commandLine.InputFiles.ToArray());
    }

    [TestMethod]
    [DataRow("-")]
    [DataRow("-1")]
    [DataRow("")]
    [DataRow("-.")]
    public void Parse_DashNotFollowedByALetterOrDash_IsAnOperand(string operand)
    {
        JqCommandLine commandLine = ParseRun("-n", operand);

        Assert.AreEqual(operand, commandLine.Program);
    }

    [TestMethod]
    public void Parse_DoubleDash_EndsOptionsSoLaterDashesAreOperands()
    {
        JqCommandLine commandLine = ParseRun("--", "-c", "--", "--arg");

        Assert.AreEqual("-c", commandLine.Program);
        Assert.IsTrue(commandLine.Pretty);
        CollectionAssert.AreEqual(new[] { "--", "--arg" }, commandLine.InputFiles.ToArray());
    }

    [TestMethod]
    [DataRow("-L", "lib")]
    [DataRow("--library-path", "lib")]
    public void Parse_LibraryPathWithParameter_TakesTheNextArgument(string option, string path)
    {
        JqCommandLine commandLine = ParseRun(option, path, ".");

        CollectionAssert.AreEqual(new[] { path }, commandLine.LibraryPaths!.ToArray());
        Assert.AreEqual(".", commandLine.Program);
    }

    [TestMethod]
    public void Parse_LibraryPathJoinedAndInBundles_TakesTheRestOfTheBundleOrTheNextArgument()
    {
        JqCommandLine commandLine = ParseRun("-Ldir", "-nLn", "-nL", "next", "-LL");

        CollectionAssert.AreEqual(new[] { "dir", "n", "next", "L" }, commandLine.LibraryPaths!.ToArray());
        Assert.IsTrue(commandLine.NullInput);
        Assert.IsNull(commandLine.Program);
    }

    [TestMethod]
    public void Parse_ArgsAndJsonArgs_SwitchWhatLaterOperandsBecome()
    {
        JqCommandLine commandLine = ParseRun(
            "-n", "-c", "--arg", "x", "1", "--arg", "x", "2", "--argjson", "y", "3",
            "--args", "$ARGS", "a", "--jsonargs", "1", "\"s\"", "--args", "b", "--", "-c", "--arg");

        Assert.AreEqual("$ARGS", commandLine.Program);
        Assert.AreEqual(
            "{\"positional\":[\"a\",1,\"s\",\"b\",\"-c\",\"--arg\"],\"named\":{\"x\":\"1\",\"y\":3}}",
            Compact(commandLine.ToArgsValue()));
        Assert.IsEmpty(commandLine.InputFiles);
    }

    [TestMethod]
    public void Parse_ArgsBeforeTheProgram_TheProgramIsStillTheFirstOperand()
    {
        JqCommandLine commandLine = ParseRun("--args", "$ARGS", "a");

        Assert.AreEqual("$ARGS", commandLine.Program);
        Assert.AreEqual("[\"a\"]", Compact(commandLine.PositionalArguments));
    }

    [TestMethod]
    public void Parse_ArgJson_KeepsTheJsonValueAndItsLiteral()
    {
        JqCommandLine commandLine = ParseRun("--argjson", "x", " 1e1000 ", "--argjson", "y", "{\"a\":1,\"a\":2}", "--argjson", "z", "nan");

        Assert.AreEqual("{\"x\":1E+1000,\"y\":{\"a\":2},\"z\":null}", Compact(commandLine.NamedArguments));
    }

    [TestMethod]
    public void Parse_ArgJsonForANameAlreadyGiven_IgnoresEvenInvalidText()
    {
        JqCommandLine commandLine = ParseRun("--arg", "x", "1", "--argjson", "x", "{", ".");

        Assert.AreEqual("{\"x\":\"1\"}", Compact(commandLine.NamedArguments));
    }

    [TestMethod]
    public void Parse_SlurpFileAndRawFile_LoadTheFiles()
    {
        FakeArgumentFileReader files = new FakeArgumentFileReader()
            .With("good.json", "1 2\r\n[3]")
            .With("raw.txt", "a\nb\xff")
            .With("empty.json", string.Empty);

        JqParseResult result = JqCommandLineParser.Parse(
            ["--slurpfile", "s", "good.json", "--rawfile", "r", "raw.txt", "--slurpfile", "e", "empty.json", "."],
            files);

        Assert.AreEqual(JqParseOutcome.Run, result.Outcome);
        Assert.AreEqual("{\"s\":[1,2,[3]],\"r\":\"a\\nb\uFFFD\",\"e\":[]}", Compact(result.CommandLine.NamedArguments));
    }

    [TestMethod]
    public void Parse_ArgumentFileForANameAlreadyGiven_IsNotRead()
    {
        FakeArgumentFileReader files = new();

        JqParseResult result = JqCommandLineParser.Parse(["--arg", "x", "1", "--slurpfile", "x", "nofile", "--rawfile", "x", "nofile"], files);

        Assert.AreEqual(JqParseOutcome.Run, result.Outcome);
        Assert.IsEmpty(files.PathsRead);
        Assert.AreEqual("{\"x\":\"1\"}", Compact(result.CommandLine.NamedArguments));
    }

    [TestMethod]
    [DataRow("--bogus", "jq: Unknown option --bogus")]
    [DataRow("---x", "jq: Unknown option ---x")]
    [DataRow("-z", "jq: Unknown option -z")]
    [DataRow("-nz", "jq: Unknown option -z")]
    [DataRow("-zh", "jq: Unknown option -z")]
    [DataRow("-n\u00e9", "jq: Unknown option -\u00c3")]
    public void Parse_UnknownOption_IsAUsageError(string option, string message)
    {
        JqParseResult result = Parse(option, ".");

        Assert.AreEqual(JqParseOutcome.Failed, result.Outcome);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(message + "\n" + Footer, ErrorText(result));
    }

    [TestMethod]
    [DataRow("8")]
    [DataRow("-2")]
    [DataRow(" 3")]
    [DataRow("3 ")]
    [DataRow("3x")]
    [DataRow("")]
    [DataRow("99999999999999999999")]
    public void Parse_IndentOutOfRangeOrNotANumber_IsAUsageError(string width)
    {
        JqParseResult result = Parse("--indent", width, ".");

        Assert.AreEqual("jq: --indent takes a number between -1 and 7\n" + Footer, ErrorText(result));
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--indent" }, "jq: --indent takes one parameter")]
    [DataRow(new[] { "--arg", "x" }, "jq: --arg takes two parameters (e.g. --arg varname value)")]
    [DataRow(new[] { "-n", "--arg" }, "jq: --arg takes two parameters (e.g. --arg varname value)")]
    [DataRow(new[] { "--argjson", "x" }, "jq: --argjson takes two parameters (e.g. --argjson varname text)")]
    [DataRow(new[] { "--rawfile", "x" }, "jq: --rawfile takes two parameters (e.g. --rawfile varname filename)")]
    [DataRow(new[] { "--slurpfile", "x" }, "jq: --slurpfile takes two parameters (e.g. --slurpfile varname filename)")]
    [DataRow(new[] { "-L" }, "-L takes a parameter: (e.g. -L /search/path or -L/search/path)")]
    [DataRow(new[] { "-nL" }, "-L takes a parameter: (e.g. -L /search/path or -L/search/path)")]
    [DataRow(new[] { "--library-path" }, "-L takes a parameter: (e.g. -L /search/path or -L/search/path)")]
    [DataRow(new[] { "--argjson", "x", "{", "." }, "jq: invalid JSON text passed to --argjson")]
    [DataRow(new[] { "--argjson", "x", "1 2", "." }, "jq: invalid JSON text passed to --argjson")]
    [DataRow(new[] { "--argjson", "x", "", "." }, "jq: invalid JSON text passed to --argjson")]
    [DataRow(new[] { "--jsonargs", "$ARGS", "1", "{" }, "jq: invalid JSON text passed to --jsonargs")]
    public void Parse_MissingOrInvalidParameter_IsAUsageError(string[] arguments, string message)
    {
        JqParseResult result = Parse(arguments);

        Assert.AreEqual(JqParseOutcome.Failed, result.Outcome);
        Assert.AreEqual(message + "\n" + Footer, ErrorText(result));
    }

    [TestMethod]
    public void Parse_SlurpFileMissing_FailsWithoutTheUsageLines()
    {
        JqParseResult result = Parse("--slurpfile", "x", "nofile", "--bogus");

        Assert.AreEqual(JqParseOutcome.Failed, result.Outcome);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual("jq: Bad JSON in --slurpfile x nofile: Could not open nofile: No such file or directory\n", ErrorText(result));
    }

    [TestMethod]
    public void Parse_RawFileUnopenable_SaysWhy()
    {
        FakeArgumentFileReader files = new FakeArgumentFileReader().WithOpenFailure("adir", "Permission denied");

        JqParseResult result = JqCommandLineParser.Parse(["--rawfile", "x", "adir"], files);

        Assert.AreEqual("jq: Bad JSON in --rawfile x adir: Could not open adir: Permission denied\n", ErrorText(result));
    }

    [TestMethod]
    [DataRow("1 {", "Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("1 }", "Unmatched '}' at line 1, column 3")]
    public void Parse_SlurpFileWithBadJson_GivesTheParseError(string text, string error)
    {
        FakeArgumentFileReader files = new FakeArgumentFileReader().With("bad.json", text);

        JqParseResult result = JqCommandLineParser.Parse(["-n", "--slurpfile", "x", "bad.json", "$x"], files);

        Assert.AreEqual("jq: Bad JSON in --slurpfile x bad.json: " + error + "\n", ErrorText(result));
        Assert.IsTrue(result.CommandLine.NullInput);
    }

    [TestMethod]
    public void Parse_UnknownOptionBeforeAnUnreadableFile_TheFirstErrorWins()
    {
        JqParseResult result = Parse("--bogus", "--slurpfile", "x", "nofile");

        Assert.AreEqual("jq: Unknown option --bogus\n" + Footer, ErrorText(result));
    }

    [TestMethod]
    [DataRow(new[] { "-h" }, JqParseOutcome.ShowHelp)]
    [DataRow(new[] { "--help", "--bogus" }, JqParseOutcome.ShowHelp)]
    [DataRow(new[] { "-hz" }, JqParseOutcome.ShowHelp)]
    [DataRow(new[] { "-nh" }, JqParseOutcome.ShowHelp)]
    [DataRow(new[] { "-V" }, JqParseOutcome.ShowVersion)]
    [DataRow(new[] { "-n", "1", "--version", "--bogus" }, JqParseOutcome.ShowVersion)]
    [DataRow(new[] { "--build-configuration", "-z" }, JqParseOutcome.ShowBuildConfiguration)]
    public void Parse_HelpVersionOrBuildConfiguration_EndsReadingThere(string[] arguments, JqParseOutcome expected)
    {
        JqParseResult result = Parse(arguments);

        Assert.AreEqual(expected, result.Outcome);
        Assert.AreEqual(0, result.ExitCode);
        Assert.IsEmpty(result.StandardError);
    }

    [TestMethod]
    public void Parse_RunTests_PassesTheRestToTheTestRunner()
    {
        JqParseResult result = Parse("-L", "lib", "--run-tests", "tests.test", "--bogus");

        Assert.AreEqual(JqParseOutcome.RunTests, result.Outcome);
        CollectionAssert.AreEqual(new[] { "tests.test", "--bogus" }, result.TestArguments.ToArray());
        CollectionAssert.AreEqual(new[] { "lib" }, result.CommandLine.LibraryPaths!.ToArray());
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqCommandLineParser.Parse(null!, new FakeArgumentFileReader()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqCommandLineParser.Parse([], null!));
    }

    [TestMethod]
    [DataRow("--x", true)]
    [DataRow("-a", true)]
    [DataRow("-Z", true)]
    [DataRow("-", false)]
    [DataRow("-1", false)]
    [DataRow("-\u00e9", false)]
    [DataRow("a-", false)]
    [DataRow("", false)]
    public void IsOptionLike_Text_MatchesIsoptish(string text, bool expected)
    {
        bool optionLike = JqCommandLineParser.IsOptionLike(text);

        Assert.AreEqual(expected, optionLike);
    }
}
