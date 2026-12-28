using Snip.Command.Abstractions;
using Snip.Jq.Options;
using Snip.StandardStreams;
using Snip.UserSettings;

namespace Snip.Jq;

/// <summary>
/// <c>snip json</c> end to end over fakes. Every expected byte and exit code was measured with the pinned jq-1.8.2
/// (Windows build, its CR LF answers; the LF answers are the same bytes as jq's Linux build writes).
/// </summary>
[TestClass]
public sealed class JqCommandTests
{
    private const string UsageFooter = "Use jq --help for help with command-line options,\nor see the jq manpage, or online docs at https://jqlang.org\n";

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream_AndIsPorted()
    {
        JqCommand command = new();

        Assert.AreEqual("json", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("jq", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/jqlang/jq"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    public void AiHelp_DescribesSnipJsonItsOptionsAndExitCodes()
    {
        string help = new JqCommand().AiHelp;

        StringAssert.StartsWith(help, "## snip json (jq 1.8.2)");
        foreach (string option in new[] { "`-n`", "`-r`", "`-s`", "`-c`", "`-e`", "`-f`", "`-L dir`", "`--arg name value`", "`--argjson name json`", "`--seq`", "`--stream`" })
        {
            StringAssert.Contains(help, option);
        }

        StringAssert.Contains(help, "Exit codes:");
        foreach (string code in new[] { "- 0:", "- 1:", "- 2:", "- 3:", "- 4:", "- 5:", "- n:" })
        {
            StringAssert.Contains(help, code);
        }
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqCommand().Run(null!));
    }

    [TestMethod]
    public void Run_RealProcessSystem_RunsTheProgram()
    {
        using StringReader input = new("{\"a\":[1,2]}");
        using StringWriter output = new();

        int exitCode = new JqCommand().Run(new SnipInvocation(["-c", ".a"], input, output, TextWriter.Null, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("[1,2]" + (OperatingSystem.IsWindows() ? "\r\n" : "\n"), output.ToString());
    }

    [TestMethod]
    public void Run_Identity_PrettyPrintsWithTwoSpaces_Exit0()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["."], "{\"a\":1}");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("{\n  \"a\": 1\n}\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_OnWindows_WritesCarriageReturnLineFeed()
    {
        (int exitCode, string output, _) = JqRunner.Run(["."], "{\"a\":1}", windows: true);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("{\r\n  \"a\": 1\r\n}\r\n", output);
    }

    [TestMethod]
    public void Run_OnWindowsWithBinary_WritesLineFeed()
    {
        (_, string output, _) = JqRunner.Run(["-n", "-c", "-b", "[1,2]"], windows: true);

        Assert.AreEqual("[1,2]\n", output);
    }

    [TestMethod]
    public void Run_NoProgram_FiltersWithIdentity()
    {
        (int exitCode, string output, _) = JqRunner.Run(["-c"], "{\"a\":1}");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("{\"a\":1}\n", output);
    }

    [TestMethod]
    [DataRow("false")]
    [DataRow("null")]
    public void Run_ExitStatusLastOutputFalseOrNull_Exit1(string input)
    {
        (int exitCode, string output, _) = JqRunner.Run(["-e", "."], input);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(input + "\n", output);
    }

    [TestMethod]
    [DataRow("null,1", 0)]
    [DataRow("1,null", 1)]
    [DataRow("empty", 4)]
    public void Run_ExitStatusWithNullInput_TheLastOutputDecides(string program, int expected)
    {
        (int exitCode, _, _) = JqRunner.Run(["-e", "-n", program]);

        Assert.AreEqual(expected, exitCode);
    }

    [TestMethod]
    [DataRow("1", "empty", 4)]
    [DataRow("", ".", 4)]
    [DataRow("1 false", "select(. == 1)", 0)]
    [DataRow("1 false", "select(. == false)", 1)]
    [DataRow("1 2", "if . == 1 then 1 else empty end", 0)]
    public void Run_ExitStatusOverInputs_TheLastInputWithOutputDecides(string input, string program, int expected)
    {
        (int exitCode, _, _) = JqRunner.Run(["-e", program], input);

        Assert.AreEqual(expected, exitCode);
    }

    [TestMethod]
    public void Run_ExitStatusAfterRuntimeError_Exit5()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-e", "error(\"x\")"], "1");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual("jq: error (at <stdin>:0): x\n", error);
    }

    [TestMethod]
    public void Run_RawStringWithExitStatus_Exit0()
    {
        (int exitCode, string output, _) = JqRunner.Run(["-e", "-r", "."], "\"x\"");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x\n", output);
    }

    [TestMethod]
    public void Run_UnknownOption_WritesUsageError_Exit2()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["--bogus", "."]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("jq: Unknown option --bogus\n" + UsageFooter, error);
    }

    [TestMethod]
    public void Run_UnknownOptionOnWindows_WritesCarriageReturnLineFeed()
    {
        (_, _, string error) = JqRunner.Run(["--indent", "8", "."], windows: true);

        Assert.AreEqual(("jq: --indent takes a number between -1 and 7\n" + UsageFooter).Replace("\n", "\r\n", StringComparison.Ordinal), error);
    }

    [TestMethod]
    public void Run_MissingInputFile_ReportsItAndRunsTheNextFirstValue_Exit2()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("good.json", "{\"a\":1}\n").WithFile("two.json", "1\n2\n");

        (int exitCode, string output, string error) = JqRunner.Run(["-c", ".", "good.json", "missing.json", "two.json"], files: files);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("{\"a\":1}\n1\n", output);
        Assert.AreEqual("jq: error: Could not open file missing.json: No such file or directory\n", error);
    }

    [TestMethod]
    public void Run_InputFileIsADirectory_ReportsIt_Exit2()
    {
        FakeJqFiles files = new FakeJqFiles().WithDirectory("d");

        (int exitCode, _, string error) = JqRunner.Run([".", "d"], files: files);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("jq: error: Could not open file d: Is a directory\n", error);
    }

    [TestMethod]
    public void Run_NullInputReadingAMissingFile_ReportsBothErrors_Exit2()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-n", "input", "missing.json"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("jq: error: Could not open file missing.json: No such file or directory\njq: error (at missing.json:0): break\n", error);
    }

    [TestMethod]
    public void Run_MissingProgramFile_Exit2()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-f", "nofile"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("jq: Could not open nofile: No such file or directory\n", error);
    }

    [TestMethod]
    public void Run_ProgramFileIsADirectory_Exit2()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-f", "sub"], files: new FakeJqFiles().WithDirectory("sub"));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("jq: Could not open sub: It's a directory\n", error);
    }

    [TestMethod]
    public void Run_ProgramFileWithNul_Exit2()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-f", "p.jq"], files: new FakeJqFiles().WithFile("p.jq", [(byte)'.', 0]));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("jq: program file contains NUL bytes\n", error);
    }

    [TestMethod]
    public void Run_FromFileWithoutProgram_WritesShortUsage_Exit2()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["-f"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(JqUsageText.ShortUsage, error);
    }

    [TestMethod]
    public void Run_ProgramFile_RunsItsProgramWithItsDirectoryAsOrigin()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("sub/p.jq", "[.a, get_prog_origin]\n");

        (int exitCode, string output, _) = JqRunner.Run(["-c", "-f", "sub/p.jq"], "{\"a\":3}", files);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("[3,\"/work/sub\"]\n", output);
    }

    [TestMethod]
    public void Run_ProgramFileInTheWorkingDirectory_HasTheWorkingDirectoryAsOrigin()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("p.jq", "get_prog_origin");

        (_, string output, _) = JqRunner.Run(["-n", "-f", "p.jq"], files: files);

        Assert.AreEqual("\"/work\"\n", output);
    }

    [TestMethod]
    public void Run_SyntaxError_WritesCompileError_Exit3()
    {
        (int exitCode, _, string error) = JqRunner.Run([".+"], "1");

        Assert.AreEqual(3, exitCode);
        StringAssert.StartsWith(error, "jq: error: syntax error, unexpected end of file");
        StringAssert.EndsWith(error, "jq: 1 compile error\n");
    }

    [TestMethod]
    public void Run_UndefinedFunction_WritesCompileError_Exit3()
    {
        (int exitCode, _, string error) = JqRunner.Run(["foo"], "1");

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual("jq: error: foo/0 is not defined at <top-level>, line 1, column 1:\n    foo\n    ^^^\njq: 1 compile error\n", error);
    }

    [TestMethod]
    public void Run_ModuleNotFound_Exit3()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-n", "import \"x\" as x; 1"], environment: new() { ["HOME"] = "/home/u" });

        Assert.AreEqual(3, exitCode);
        Assert.AreEqual("jq: error: module not found: x\n\njq: 1 compile error\n", error);
    }

    [TestMethod]
    public void Run_LibraryPath_ImportsAModuleFromIt()
    {
        FakeJqFiles files = new FakeJqFiles().WithDirectory("/work/lib").WithFile("/work/lib/a.jq", "def f: \"from a\";");

        (int exitCode, string output, _) = JqRunner.Run(["-n", "-c", "-L", "lib", "import \"a\" as a; a::f, get_search_list"], files: files);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"from a\"\n[\"/work/lib\"]\n", output);
    }

    [TestMethod]
    public void Run_NoLibraryPath_SearchesJqsDefaultsFromTheExecutablesDirectory()
    {
        (_, string output, _) = JqRunner.Run(["-n", "-c", "[get_search_list, get_prog_origin, get_jq_origin]"]);

        Assert.AreEqual("[[\"~/.jq\",\"$ORIGIN/../lib/jq\",\"$ORIGIN/../lib\"],\"/work\",\"/opt/snip\"]\n", output);
    }

    [TestMethod]
    public void Run_HomeHoldsADotJqFile_LoadsItsDefinitions()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("/home/u/.jq", "def hello: \"hi\";");

        (int exitCode, string output, _) = JqRunner.Run(["-n", "hello"], files: files, environment: new() { ["HOME"] = "/home/u" });

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"hi\"\n", output);
    }

    [TestMethod]
    public void Run_RuntimeError_ReportsThePosition_AndGoesOnToTheNextInput()
    {
        (int exitCode, string output, string error) = JqRunner.Run([".a"], "1 {\"a\":2}");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("2\n", output);
        Assert.AreEqual("jq: error (at <stdin>:0): Cannot index number with string (\"a\")\n", error);
    }

    [TestMethod]
    public void Run_RuntimeErrorOnTheLastInput_Exit5()
    {
        (int exitCode, _, string error) = JqRunner.Run(["error(\"x\")"], "1\n2\n");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual("jq: error (at <stdin>:1): x\njq: error (at <stdin>:2): x\n", error);
    }

    [TestMethod]
    [DataRow("error({a:1})", "jq: error (at <stdin>:0) (not a string): {\"a\":1}\n")]
    [DataRow("error(null)", "jq: error (at <stdin>:0) (not a string): null\n")]
    public void Run_ErrorNotAString_ReportsItAsJson_Exit5(string program, string expected)
    {
        (int exitCode, _, string error) = JqRunner.Run([program], "1");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Run_ErrorWithNullInput_PositionIsUnknown_Exit5()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-n", "error(\"x\")"]);

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual("jq: error (at <unknown>): x\n", error);
    }

    [TestMethod]
    public void Run_InputParseError_WritesWhatCameBefore_Exit5()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["-c", "."], "1 {");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual("1\n", output);
        Assert.AreEqual("jq: parse error: Unfinished JSON term at EOF at line 1, column 3\n", error);
    }

    [TestMethod]
    public void Run_SeqParseError_IsIgnored_Exit0()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["--seq", "."], "1 2");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("jq: ignoring parse error: Unfinished abandoned text at EOF at line 1, column 3\n", error);
    }

    [TestMethod]
    public void Run_ParseErrorReadByInput_IsAnErrorTryCatches()
    {
        (int exitCode, string output, _) = JqRunner.Run(["-n", "try input catch ."], "{");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"Unfinished JSON term at EOF at line 1, column 1\"\n", output);
    }

    [TestMethod]
    public void Run_ParseErrorReadByInputUncaught_Exit5()
    {
        (int exitCode, _, string error) = JqRunner.Run(["-n", "input"], "{");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual("jq: error (at <stdin>:0): Unfinished JSON term at EOF at line 1, column 1\n", error);
    }

    [TestMethod]
    public void Run_RawOutput0WithNul_ReportsIt_Exit5()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["--raw-output0", "."], "\"a\\u0000b\"");

        Assert.AreEqual(5, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("jq: error (at <stdin>:0): Cannot dump a string containing NUL with --raw-output0 option\n", error);
    }

    [TestMethod]
    [DataRow("1", "halt_error", 5, "1\n")]
    [DataRow("\"bye\\n\"", "halt_error", 5, "bye\n")]
    [DataRow("1", "\"x\"|halt_error(7)", 7, "x")]
    [DataRow("1", "{a:1}|halt_error", 5, "{\"a\":1}\n")]
    [DataRow("1", "halt", 0, "")]
    public void Run_Halt_WritesItsMessage_AndExitsWithItsCode(string input, string program, int expected, string expectedError)
    {
        (int exitCode, string output, string error) = JqRunner.Run([program], input);

        Assert.AreEqual(expected, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
    }

    /// <summary>jq-1.8.2's exit codes (measured on Windows), without and then with <c>-e</c>.</summary>
    [TestMethod]
    [DataRow("halt_error", 5, 5)]
    [DataRow("halt_error(0)", 0, 0)]
    [DataRow("halt_error(3)", 3, 3)]
    [DataRow("halt_error(-3)", 0, 3)]
    [DataRow("halt_error(-1)", 0, 1)]
    [DataRow("halt_error(-4)", 0, 4)]
    [DataRow("halt_error(1.7)", 1, 1)]
    [DataRow("halt_error(-0.9)", 0, 0)]
    [DataRow("halt_error(-1.7)", 0, 1)]
    [DataRow("halt_error(256)", 256, 256)]
    [DataRow("halt_error(-300)", 0, 300)]
    [DataRow("halt_error(1e10)", 0, int.MinValue)]
    [DataRow("halt_error(nan)", 0, int.MinValue)]
    public void Run_HaltErrorCode_ExitsWithItOrZero_AndWithItsAbsoluteValueUnderExitStatus(string program, int expected, int expectedWithExitStatus)
    {
        (int exitCode, _, string error) = JqRunner.Run([program], "1");
        (int exitCodeWithExitStatus, _, string errorWithExitStatus) = JqRunner.Run(["-e", program], "1");

        Assert.AreEqual((expected, "1\n"), (exitCode, error));
        Assert.AreEqual((expectedWithExitStatus, "1\n"), (exitCodeWithExitStatus, errorWithExitStatus));
    }

    /// <summary>-4 is jq's own "no output" code, so <c>-e</c> then looks at what the earlier inputs gave (measured).</summary>
    [TestMethod]
    [DataRow("if . == 2 then halt_error(-4) else . end", 0)]
    [DataRow("if . == 2 then halt_error(-4) else null end", 1)]
    [DataRow("if . == 2 then halt_error(-3) else null end", 3)]
    public void Run_HaltErrorAfterAnEarlierOutput_MinusFourExitsByThatOutput(string program, int expected)
    {
        (int exitCode, _, string error) = JqRunner.Run(["-e", program], "1 2 3");

        Assert.AreEqual((expected, "2\n"), (exitCode, error));
    }

    [TestMethod]
    public void Run_Halt_ReadsNoFurtherInput()
    {
        (int exitCode, string output, _) = JqRunner.Run(["if . == 2 then halt else . end"], "1 2 3");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1\n", output);
    }

    [TestMethod]
    public void Run_HaltErrorOnWindows_TurnsLineFeedsIntoCarriageReturnLineFeed()
    {
        (_, _, string error) = JqRunner.Run(["halt_error"], "\"bye\\n\"", windows: true);

        Assert.AreEqual("bye\r\n", error);
    }

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Run_Help_WritesTheHelpForThePlatform(string option)
    {
        (int exitCode, string output, _) = JqRunner.Run([option]);
        (_, string windowsOutput, _) = JqRunner.Run([option], windows: true);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(JqUsageText.Help(includeBinaryOption: false), output);
        Assert.AreEqual(JqUsageText.Help(includeBinaryOption: true).Replace("\n", "\r\n", StringComparison.Ordinal), windowsOutput);
    }

    [TestMethod]
    public void Run_Version_WritesJqsVersion()
    {
        (int exitCode, string output, _) = JqRunner.Run(["-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("jq-1.8.2\n", output);
    }

    [TestMethod]
    public void Run_BuildConfiguration_WritesThePlatformsReleaseConfiguration()
    {
        (int exitCode, string output, _) = JqRunner.Run(["--build-configuration"], windows: true);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(JqUsageText.BuildConfiguration("win-x64").Replace("\n", "\r\n", StringComparison.Ordinal), output);
    }

    [TestMethod]
    public void Run_BuildConfigurationVariable_IsTheReleaseConfigurationUnlessNamed()
    {
        (_, string output, _) = JqRunner.Run(["-n", "-c", "$JQ_BUILD_CONFIGURATION"]);
        (_, string named, _) = JqRunner.Run(["-n", "-c", "--arg", "ARGS", "1", "--arg", "JQ_BUILD_CONFIGURATION", "z", "$ARGS, $JQ_BUILD_CONFIGURATION"]);

        Assert.AreEqual("\"" + JqUsageText.BuildConfiguration("linux-x64").TrimEnd('\n') + "\"\n", output);
        Assert.AreEqual("{\"positional\":[],\"named\":{\"ARGS\":\"1\",\"JQ_BUILD_CONFIGURATION\":\"z\"}}\n\"z\"\n", named);
    }

    [TestMethod]
    public void Run_NamedAndPositionalArguments_AreVariables()
    {
        (_, string output, _) = JqRunner.Run(["-n", "-c", "--arg", "v", "1", "--argjson", "j", "[1]", "[$v,$j,$ARGS]", "--args", "a"]);

        Assert.AreEqual("[\"1\",[1],{\"positional\":[\"a\"],\"named\":{\"v\":\"1\",\"j\":[1]}}]\n", output);
    }

    [TestMethod]
    public void Run_SlurpfileAndRawfile_ReadTheFiles()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("two.json", "1\n2\n").WithFile("lines.txt", "a\nb\n");

        (_, string output, _) = JqRunner.Run(["-n", "-c", "--slurpfile", "s", "two.json", "--rawfile", "r", "lines.txt", "[$s,$r]"], files: files);

        Assert.AreEqual("[[1,2],\"a\\nb\\n\"]\n", output);
    }

    [TestMethod]
    public void Run_RunTests_IsNotYetPorted_Exit2()
    {
        (int exitCode, _, string error) = JqRunner.Run(["--run-tests"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("snip json: --run-tests is not yet ported from jq.\n", error);
    }

    [TestMethod]
    [DataRow("--debug-dump-disasm")]
    [DataRow("--debug-trace")]
    [DataRow("--debug-trace=all")]
    public void Run_DebuggingOptions_AreNotYetPorted_Exit2(string option)
    {
        (int exitCode, _, string error) = JqRunner.Run([option, "-n", "1"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("snip json: --debug-dump-disasm and --debug-trace is not yet ported from jq.\n", error);
    }

    [TestMethod]
    public void Run_InvalidJqColors_WarnsAndKeepsTheDefaults()
    {
        (int exitCode, string output, string error) = JqRunner.Run(["-n", "-C", "null"], environment: new() { ["JQ_COLORS"] = "x" });

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\u001b[0;90mnull\u001b[0m\n", output);
        Assert.AreEqual("Failed to set $JQ_COLORS\n", error);
    }

    [TestMethod]
    public void Run_JqColors_ColourOnlyWithColourOutput()
    {
        (_, string coloured, _) = JqRunner.Run(["-n", "-C", "null"], environment: new() { ["JQ_COLORS"] = "0;31" });
        (_, string plain, _) = JqRunner.Run(["-n", "null"], environment: new() { ["JQ_COLORS"] = "0;31" });

        Assert.AreEqual("\u001b[0;31mnull\u001b[0m\n", coloured);
        Assert.AreEqual("null\n", plain);
    }

    [TestMethod]
    public void Run_StderrAndDebug_WriteToStandardError()
    {
        (_, string output, string error) = JqRunner.Run(["-n", "-c", "\"x\\ny\"|stderr, debug, ({a:1}|stderr)"]);

        Assert.AreEqual("\"x\\ny\"\n\"x\\ny\"\n{\"a\":1}\n", output);
        Assert.AreEqual("x\ny[\"DEBUG:\",\"x\\ny\"]\n{\"a\":1}", error);
    }

    [TestMethod]
    public void Run_EnvAndEnvVariable_GiveTheEnvironment()
    {
        (_, string output, _) = JqRunner.Run(["-n", "-c", "env.A, $ENV.A"], environment: new() { ["A"] = "b" });

        Assert.AreEqual("\"b\"\n\"b\"\n", output);
    }

    [TestMethod]
    public void Run_InputFilenameAndLineNumber_FollowTheInput()
    {
        (_, string output, _) = JqRunner.Run(["-c", "[., input_line_number, input_filename]"], "1\n2\n3");

        Assert.AreEqual("[1,1,\"<stdin>\"]\n[2,2,\"<stdin>\"]\n[3,2,\"<stdin>\"]\n", output);
    }

    [TestMethod]
    public void Run_Unbuffered_WritesEveryResult()
    {
        (_, string output, _) = JqRunner.Run(["--unbuffered", "-c", ".,."], "1");

        Assert.AreEqual("1\n1\n", output);
    }

    [TestMethod]
    public void Run_EveryBuiltinLibrary_IsRegistered()
    {
        string program = "[(\"a b\"|ascii_upcase), (2|sqrt), ({}|setpath([\"a\"];1)), (0|todate), ([3,1]|sort)]";

        (int exitCode, string output, _) = JqRunner.Run(["-n", "-c", program]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("[\"A B\",1.4142135623730951,{\"a\":1},\"1970-01-01T00:00:00Z\",[1,3]]\n", output);
    }

    [TestMethod]
    public void Run_NonTailRecursionTenThousandDeep_RunsOnTheLargeStack()
    {
        (int exitCode, string output, _) = JqRunner.Run(["-n", "def f: if . == 0 then 0 else (. - 1 | f) + 1 end; 10000 | f"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("10000\n", output);
    }

    [TestMethod]
    [DataRow(true, 2, "jq: error: writing output failed: Invalid argument\r\n")]
    [DataRow(false, 141, "")]
    public void Run_ReaderOfTheOutputIsGone_EndsAsJqDoesOnThePlatform(bool windows, int expectedExitCode, string expectedError)
    {
        JqCommand command = new(JqRunner.System(new FakeJqFiles(), windows, []));
        using StringReader input = new("1 2");
        using OutputWithoutReader output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(["."], input, output, error, CancellationToken.None));

        Assert.AreEqual((expectedExitCode, expectedError), (exitCode, error.ToString()));
    }

    [TestMethod]
    [DataRow(true, "\"Thursday, January 1, 1970 12:00:00 AM\"\r\n")]
    [DataRow(false, "\"Thu Jan  1 00:00:00 1970\"\n")]
    public void Run_DateBuiltin_AnswersAsThePlatformsJqDoes(bool windows, string expected)
    {
        (int exitCode, string output, _) = JqRunner.Run(["-n", "0 | strftime(\"%#c\")"], windows: windows);

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    [DataRow(true, "[2015,2,5,18,53,41,4,63]\r\n\"18 EST -0500\"\r\n1425581621\r\n")]
    [DataRow(false, "[2015,2,5,23,53,41,4,63]\n\"23 UTC +0000\"\n1425599621\n")]
    public void Run_LocalTimeBuiltins_ReadTheZoneOfTzThemselvesOnlyOnWindows(bool windows, string expected)
    {
        (int exitCode, string output, _) = JqRunner.Run(
            ["-n", "-c", "1425599621 | localtime, strflocaltime(\"%H %Z %z\"), (localtime | mktime)"],
            windows: windows,
            environment: new Dictionary<string, string> { ["TZ"] = "EST5EDT" });

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    [DataRow("LC_ALL")]
    [DataRow("LC_TIME")]
    [DataRow("LANG")]
    public void Run_PercentXOnMacOs_IsTheDateOfTheLocaleUnlessUserSettingsAreIgnored(string variable)
    {
        Dictionary<string, string> environment = new() { [variable] = "en_US.UTF-8" };
        JqSystem system = JqRunner.System(new FakeJqFiles(), windows: false, environment);
        system = system with { RuntimeIdentifier = "osx-arm64", ReadVariable = UserSettingsGate.WithoutIgnoredSettings(system.ReadVariable) };

        string asTheUser = RunOn(system, "0 | strftime(\"%x\")");
        string asAnMcpCall;
        using (UserSettingsGate.StartIgnoring())
        {
            asAnMcpCall = RunOn(system, "0 | strftime(\"%x\")");
        }

        Assert.AreEqual(("\"01/01/1970\"\n", "\"01/01/70\"\n"), (asTheUser, asAnMcpCall));
    }

    private static string RunOn(JqSystem system, string program)
    {
        using StringReader input = new(string.Empty);
        using StringWriter output = new();
        using StringWriter error = new();
        new JqCommand(system).Run(new SnipInvocation(["-n", program], input, output, error, CancellationToken.None));
        return output.ToString();
    }

    [TestMethod]
    public void Run_LocalTimeOnLinux_ReadsTheZoneFileTzAndTzdirName()
    {
        List<string> asked = [];
        Dictionary<string, string> environment = new() { ["TZ"] = "EST5EDT", ["TZDIR"] = "/zones" };
        JqCommand command = new(JqRunner.System(new FakeJqFiles(), windows: false, environment) with
        {
            ReadZoneFile = path =>
            {
                asked.Add(path);
                return null;
            },
        });
        using StringReader input = new(string.Empty);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(["-n", "1425599621 | strflocaltime(\"%H %Z %z\")"], input, output, error, CancellationToken.None));

        // No file, so the text is read as glibc reads a POSIX zone.
        Assert.AreEqual((0, "\"18 EST -0500\"\n"), (exitCode, output.ToString()));
        CollectionAssert.AreEqual(new[] { "/zones/EST5EDT" }, asked);
    }

    [TestMethod]
    [DataRow(true, -1073740791, "1\r\n", "jq: error: cannot allocate memory\r\n")]
    [DataRow(false, 134, "1\n", "jq: error: cannot allocate memory\n")]
    public void Run_EndlessRecursion_EndsAsJqAbortsAndReadsNoFurtherInput(bool windows, int expectedExitCode, string expectedOutput, string expectedError)
    {
        JqCommand command = new(JqRunner.System(new FakeJqFiles(), windows, []) with { GeneratorLimit = 1000 });
        using StringReader input = new("1 2");
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(["def f: 1 + f; ., try f catch 5"], input, output, error, CancellationToken.None));

        Assert.AreEqual((expectedExitCode, expectedOutput, expectedError), (exitCode, output.ToString(), error.ToString()));
    }

    /// <summary>Standard output once the program reading it has gone.</summary>
    private sealed class OutputWithoutReader : StringWriter
    {
        public override void Write(char value) => throw new OutputReaderGoneException();

        public override void Write(string? value) => throw new OutputReaderGoneException();
    }
}
