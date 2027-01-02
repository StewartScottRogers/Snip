using System.Text;

namespace Snip.Jq;

/// <summary><c>--run-tests</c>. Every expected text is jq-1.8.2's, measured on the same test file.</summary>
[TestClass]
public sealed class JqRunTestsTests
{
    private const string SelfTests =
        "Test jq_state: .[]\nTest jq_state: .[] | if .%2 == 0 then halt_error else . end\nTest jq_compile_args with array args\n" +
        "  subtest: 42\n  subtest: $val\n  subtest: $x + $y\n  subtest: $a + $b + $c\n  subtest: $x * $y\n" +
        "Test jq recompile on same state\nTest jq exhaust and reuse\n";

    private const string ThreeTests = ".\n1\n1\n\n.\n2\n2\n\n.\n3\n3\n";

    private static (int ExitCode, string Output, string Error) RunFile(string tests, params string[] arguments) =>
        JqRunner.Run(["--run-tests", .. arguments, "a.test"], files: new FakeJqFiles().WithFile("a.test", tests));

    private static string Passed(int count, int skipped = 0) => $"{count} of {count} tests passed (0 malformed, {skipped} skipped)\n";

    [TestMethod]
    public void Run_PassingTests_WritesEachAndTheSelfTestHeadings_Exit0()
    {
        (int exitCode, string output, string error) = RunFile("# comment\n" + ThreeTests);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "Test #1: '.' at line number 2\nTest #2: '.' at line number 6\nTest #3: '.' at line number 10\n" + Passed(3) + SelfTests,
            output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow(".a\n{\"a\":2}\n3\n", "*** Expected 3, but got 2 for test at line number 3: .a\n", 0)]
    [DataRow(".[]\n[1,2]\n1\n", "*** Superfluous result: 2 for test at line number 3, .[]\n", 1)]
    [DataRow(".[]\n[1]\n1\n2\n", "*** Insufficient results for test at line number 4: .[]\n", 0)]
    [DataRow("error(\"boom\")\nnull\n1\n", "*** Insufficient results for test at line number 3: error(\"boom\")\n", 0)]
    [DataRow("halt\n1\n1\n", "*** Insufficient results for test at line number 3: halt\n", 0)]
    [DataRow("input\n1\n1\n", "*** Insufficient results for test at line number 3: input\n", 0)]
    [DataRow("input_line_number\n1\n1\n", "*** Insufficient results for test at line number 3: input_line_number\n", 0)]
    [DataRow("get_jq_origin\n1\nnull\n", "*** Insufficient results for test at line number 3: get_jq_origin\n", 0)]
    [DataRow("get_prog_origin\n1\nnull\n", "*** Insufficient results for test at line number 3: get_prog_origin\n", 0)]
    [DataRow(".\n{\"b\":1,\"a\":2}\n{\"a\":2,\"b\":3}\n", "*** Expected {\"a\":2,\"b\":3}, but got {\"b\":1,\"a\":2} for test at line number 3: .\n", 0)]
    [DataRow(".\n{bad\n1\n", "*** Input is invalid on line 2: {bad\n\n", 1)]
    [DataRow(".\n\n\n", "*** Input is invalid on line 2: \n\n", 1)]
    [DataRow(".\n1\n{bad\n", "*** Expected result is invalid on line 3: {bad\n\n", 1)]
    [DataRow(".\n1\n1 2\n", "*** Expected result is invalid on line 3: 1 2\n\n", 1)]
    public void Run_FailingTest_SaysWhy_Exit1(string tests, string why, int malformed)
    {
        (int exitCode, string output, string error) = RunFile(tests);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(
            $"Test #1: '{tests.Split('\n')[0]}' at line number 1\n{why}0 of 1 tests passed ({malformed} malformed, 0 skipped)\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_NotANumber_EqualsNothing_AndInfinityDoesNotSurviveReparsing()
    {
        (_, string output, _) = RunFile(".\n[NaN]\n[NaN]\n\n.\nInfinity\nInfinity\n");

        StringAssert.Contains(output, "*** Expected [null], but got [null] for test at line number 3: .\n");
        StringAssert.Contains(output, "*** Expected result should be equal after reparsing, but got [null] for test at line 3: [NaN]\n\n");
        StringAssert.Contains(output, "*** Expected result should be equal after reparsing, but got 1.7976931348623157E+308 for test at line 7: Infinity\n\n");
        StringAssert.Contains(output, "0 of 2 tests passed (0 malformed, 0 skipped)\n");
    }

    [TestMethod]
    public void Run_ProgramThatDoesNotCompile_WritesJqsErrors_Exit1()
    {
        (int exitCode, string output, string error) = RunFile("$x\n1\n1\n");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Test #1: '$x' at line number 1\n*** Test program failed to compile at line 1: $x\n0 of 1 tests passed (1 malformed, 0 skipped)\n", output);
        Assert.AreEqual("jq: error: $x is not defined at <top-level>, line 1, column 1:\n    $x\n    ^^\njq: 1 compile error\n", error);
    }

    [TestMethod]
    [DataRow("%%FAIL\n$nn, $mm\njq: error: $mm is not defined at <top-level>, line 1, column 6:\n    $nn, $mm\n         ^^^\n")]
    [DataRow("%%FAIL IGNORE MSG\n@\nwhatever\n")]
    public void Run_ExpectedCompileError_Passes_Exit0(string tests)
    {
        (int exitCode, string output, string error) = RunFile(tests);

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, Passed(1));
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow(
        "%%FAIL\n$nn\njq: error: $mm is not defined\n",
        "*** Erroneous program failed with 'jq: error: $nn is not defined at <top-level>, line 1, column 1:', but expected 'jq: error: $mm is not defined' at line number 3: $nn\n",
        1)]
    [DataRow(
        "%%FAIL\n$nn\njq: error: $nn is not defined\n",
        "*** Erroneous program failed with extra message ' at <top-level>, line 1, column 1:' at line 3: $nn\n",
        1)]
    [DataRow("%%FAIL\n.\nx\n", "*** Test program compiled successfully, but should fail at line number 2: .\n", 1)]
    public void Run_WrongCompileError_SaysWhy_Exit1(string tests, string why, int malformed)
    {
        (int exitCode, string output, _) = RunFile(tests);

        Assert.AreEqual(1, exitCode);
        StringAssert.EndsWith(output, $"{why}0 of 1 tests passed ({malformed} malformed, 0 skipped)\n");
    }

    [TestMethod]
    public void Run_CompileErrorAfterASkippedFailTest_IsKeptNotWritten()
    {
        (_, string output, string error) = RunFile("%%FAIL\n@\nx\n\n.+\n1\n1\n", "--skip", "1");

        StringAssert.Contains(output, "*** Test program failed to compile at line 5: .+\n");
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_SkipAndTake_RunsThoseAsked()
    {
        (int exitCode, string output, _) = RunFile(ThreeTests, "--skip", " +1x", "--take", "1");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "Skipped 1 tests\nTest #2: '.' at line number 5\nHit the number of tests limit (1), breaking\n" + Passed(1, 1) + SelfTests, output);
    }

    [TestMethod]
    [DataRow("x", "-5", 3)]
    [DataRow("-1", "", -1)]
    public void Run_LimitsThatAreNotCounts(string skip, string take, int run)
    {
        (_, string output, _) = RunFile(ThreeTests, "--skip", skip, "--take", take);

        StringAssert.Contains(output, run < 0 ? Passed(0) : Passed(run));
    }

    [TestMethod]
    public void Run_SkipPastTheEnd_Warns_Exit2()
    {
        (int exitCode, string output, _) = RunFile(ThreeTests, "--skip", "99999999999999999999");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("0 of 0 tests passed (0 malformed, 3 skipped)\nWARN: skipped past the end of file, exiting with status 2\n", output);
    }

    [TestMethod]
    [DataRow("--skip")]
    [DataRow("--take")]
    public void Run_LimitWithoutItsNumber_Exit1(string option)
    {
        (int exitCode, string output, string error) = JqRunner.Run(["--run-tests", option]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"{option} requires an argument\n", error);
    }

    [TestMethod]
    public void Run_NoFile_ReadsStandardInput_InTextModeOnWindowsWithoutBinary()
    {
        (int exitCode, string output, _) = JqRunner.Run(["--run-tests"], ".\r\n1\r\n1\r\n\u001a.", windows: true);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Test #1: '.' at line number 1\r\n1 of 1 tests passed");

        (_, string binary, _) = JqRunner.Run(["-b", "--run-tests"], ".\n1\n1\n", windows: true);
        StringAssert.StartsWith(binary, "Test #1: '.' at line number 1\n1 of 1 tests passed");
    }

    [TestMethod]
    public void Run_FileOnWindows_IsReadInTextMode()
    {
        (int exitCode, _, _) = JqRunner.Run(["--run-tests", "a.test"], files: new FakeJqFiles().WithFile("a.test", ".\r\n1\r\n1\r\n"), windows: true);

        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TwoFiles_StopsAtTheFirstThatFails()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("bad.test", ".\n1\n2\n").WithFile("a.test", ThreeTests);

        (int exitCode, string output, _) = JqRunner.Run(["--run-tests", "bad.test", "a.test"], files: files);

        Assert.AreEqual(1, exitCode);
        StringAssert.EndsWith(output, "0 of 1 tests passed (0 malformed, 0 skipped)\n");
    }

    [TestMethod]
    [DataRow("nofile", false, "fopen: No such file or directory\n")]
    [DataRow("d", true, "fopen: Permission denied\r\n")]
    public void Run_UnopenableFile_Exit1(string path, bool windows, string message)
    {
        FakeJqFiles files = new FakeJqFiles().WithDirectory("d");
        if (windows)
        {
            files = new FakeJqFiles().WithUnopenable("d", "Permission denied");
        }

        (int exitCode, string output, string error) = JqRunner.Run(["--run-tests", path], files: files, windows: windows);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(message, error);
    }

    [TestMethod]
    public void Run_DirectoryElsewhereThanWindows_HasNoTests_Exit0()
    {
        (int exitCode, string output, _) = JqRunner.Run(["--run-tests", "d"], files: new FakeJqFiles().WithDirectory("d"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Passed(0) + SelfTests, output);
    }

    [TestMethod]
    public void Run_FileThatFailsToBeRead_EndsThere()
    {
        FakeJqFiles files = new FakeJqFiles().WithInputStream("a.test", new FailingStream(".\n1\n1\n"));

        (int exitCode, string output, string error) = JqRunner.Run(["--run-tests", "a.test"], files: files);

        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(output, Passed(1));
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_FileEndingBeforeAnInput_IsMalformed()
    {
        (int exitCode, string output, _) = RunFile(".\n");

        Assert.AreEqual(1, exitCode);
        StringAssert.EndsWith(output, "0 of 1 tests passed (1 malformed, 0 skipped)\n");
    }

    [TestMethod]
    public void Run_Lines_EndAtANul_AndAreCutAt4095Bytes()
    {
        (_, string nul, _) = RunFile(".a\0.b\n{\"a\":1}\n1\n");
        StringAssert.Contains(nul, "Test #1: '.a' at line number 1\n");

        (_, string unterminated, _) = RunFile(".\n1\n1");
        StringAssert.Contains(unterminated, Passed(1));

        (_, string longLine, _) = RunFile(".\n\"" + new string('0', 5000) + "\"\n1\n");
        StringAssert.Contains(longLine, "*** Input is invalid on line 2: \"0000");
    }

    [TestMethod]
    public void Run_DebugAndStderr_WriteNothing_AndEnvironmentIsReadable()
    {
        (int exitCode, _, string error) = JqRunner.Run(
            ["--run-tests", "a.test"],
            files: new FakeJqFiles().WithFile("a.test", "debug|stderr\n1\n1\n\ninput_filename\n1\nnull\n\nenv.A, $ENV.A\n1\n\"b\"\n\"b\"\n"),
            environment: new Dictionary<string, string> { ["A"] = "b" });

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_Modules_AreFoundOnlyThroughL()
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("/work/lib/foo.jq", "def g: 7;").WithFile("a.test", "include \"foo\"; g\n1\n7\n");

        Assert.AreEqual(1, JqRunner.Run(["--run-tests", "a.test"], files: files).ExitCode);
        Assert.AreEqual(0, JqRunner.Run(["-L", "lib", "--run-tests", "a.test"], files: files).ExitCode);
    }

    [TestMethod]
    [DataRow(false, 134)]
    [DataRow(true, -1073740791)]
    public void Run_ProgramThatRecursesTooDeep_Aborts(bool windows, int expected)
    {
        FakeJqFiles files = new FakeJqFiles().WithFile("a.test", "def f: 1 + f; f\n1\n1\n");
        JqCommand command = new(JqRunner.System(files, windows, []) with { GeneratorLimit = 100 });
        using StringWriter error = new();

        int exitCode = command.Run(new(["--run-tests", "a.test"], TextReader.Null, TextWriter.Null, error, CancellationToken.None));

        Assert.AreEqual(expected, exitCode);
        StringAssert.Contains(error.ToString(), "cannot allocate memory");
    }

    [TestMethod]
    [DataRow("--debug-dump-disasm")]
    [DataRow("--debug-trace")]
    public void Run_RunTestsWithDisassembly_IsNotYetPorted_Exit2(string option)
    {
        (int exitCode, _, string error) = JqRunner.Run([option, "--run-tests"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("snip json: --debug-dump-disasm and --debug-trace is not yet ported from jq.\n", error);
    }

    private sealed class FailingStream(string before) : MemoryStream(Encoding.UTF8.GetBytes(before))
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            int length = base.Read(buffer, offset, count);
            return length > 0 ? length : throw new IOException("gone");
        }
    }
}
