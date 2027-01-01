using System.Globalization;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Runs <c>snip data</c> and the pinned mlr 6.24.0 on the same fixture, and asserts that exit code, standard output
/// and standard error are the same byte for byte.
/// </summary>
/// <remarks>
/// <c>MLRRC=__none__</c> and <c>MLR_NO_COLOR=true</c> are set, and <c>TZ</c> and Miller's other variables removed, for
/// both programs, so the developer's own settings do not leak in. A case ends Inconclusive until
/// <c>SNIP_UPSTREAM_MILLER</c> names the pinned binary.
/// </remarks>
internal static class MillerComparer
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The files every case runs beside. Every line ending is written out, so the bytes are the same on every platform.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("in.csv", "a,b\n1,2\n3,4\n")
        .AddFile("rag.csv", "a,b\n1,2,3\n")
        .AddFile("shapes.csv", "color,shape,k,x,y\nred,square,1,0.5,10\nblue,circle,2,1.25,20\nred,circle,3,-3,15\nblue,square,4,2e2,5\nred,square,5,,7\nred,square,1,0.5,10\n")
        .AddFile("colors.csv", "color,code\nred,R\ngreen,G\n")
        .AddFile("gaps.csv", "a,b,c\n1,,3\n,,\n4,x,\n")
        .AddFile("long.csv", "id,key,value\n1,x,3\n1,y,4\n2,x,5\n2,y,6\n")
        .AddFile("packed.csv", "id,v\n1,a;b;c\n2,d\n3,\n")
        .AddFile("times.csv", "t,u\n0,x\n1500000000,-1\n1500000000.123456,\n")
        .AddFile("sparse.jsonl", "{\"a\":1}\n{\"b\":2,\"c\":{\"d\":3}}\n{\"a\":4,\"c\":5}\n")
        .AddFile("command.mlr", "end{print system(\"echo x>> ../started.txt\")}")
        .AddFile("noshell.mlrrc", "no-shell\n")
        .AddFile("prepipe.mlrrc", "prepipe echo x>> ../started.txt\n")
        .AddFile("strings.mlrrc", "infer-none\n")
        .AddFile("noshell.args", "--no-shell -n\n")
        .AddFile("time.args", "--time -n\n")
        .AddFile("left.yaml", "- a: 1\n  k: {x: 5}\n- a: 3\n  k: ~\n- a: 9\n");

    private static readonly Dictionary<string, string?> NeutralEnvironment = new()
    {
        ["MLRRC"] = "__none__",
        ["MLR_NO_COLOR"] = "true",
        ["MLR_ALWAYS_COLOR"] = null,
        ["MLR_KEY_COLOR"] = null,
        ["MLR_VALUE_COLOR"] = null,
        ["MLR_PASS_COLOR"] = null,
        ["MLR_FAIL_COLOR"] = null,
        ["MLR_HELP_COLOR"] = null,
        ["MLR_HELP_JSON"] = null,
        ["MLR_NO_SHELL"] = null,
        ["MLR_ERRORS_JSON"] = null,
        ["MLR_OFMT"] = null,
        ["NO_COLOR"] = null,
        ["TZ"] = null,
        ["ZONEINFO"] = null,
        ["GOROOT"] = null,
    };

    /// <summary>Compares the two programs, each with empty standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static Task<ProcessResult> AssertMatchesAsync(TestContext context, params string[] arguments) =>
        AssertMatchesWithInputAsync(context, string.Empty, arguments);

    /// <summary>Runs the two programs, each with empty standard input, and asserts nothing: for a case whose outputs are compared only in part.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>What both produced.</returns>
    public static Task<DifferentialOutcome> RunBothAsync(TestContext context, params string[] arguments) =>
        RunCaseAsync(context, new DifferentialCase(["data"], arguments) { Environment = NeutralEnvironment });

    /// <summary>Compares the two programs, each with empty standard input, and also the files each leaves in the fixture.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static Task<ProcessResult> AssertMatchesWithWrittenFilesAsync(TestContext context, params string[] arguments) =>
        AssertCaseMatchesAsync(context, new DifferentialCase(["data"], arguments) { Environment = NeutralEnvironment, ComparesWrittenFiles = true });

    /// <summary>Compares the two programs, each with empty standard input and with environment variables of the case's own.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static Task<ProcessResult> AssertMatchesInEnvironmentAsync(
        TestContext context, IReadOnlyDictionary<string, string?> environment, params string[] arguments) =>
        AssertCaseMatchesAsync(context, new DifferentialCase(["data"], arguments) { Environment = NeutralEnvironmentWith(environment) });

    /// <summary>
    /// Compares the two programs with environment variables of the case's own, and gives what their commands appended to
    /// <c>../started.txt</c>, which lies beside the fixture and so outlives it: one line per command that ran.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="environment">The variables set over the neutral ones.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals, and how many lines the commands of both programs wrote.</returns>
    public static async Task<(ProcessResult Result, int StartedCommands)> AssertMatchesCountingStartedCommandsAsync(
        TestContext context, IReadOnlyDictionary<string, string> environment, params string[] arguments)
    {
        Dictionary<string, string?> variables = new(NeutralEnvironment);
        foreach ((string name, string value) in environment)
        {
            variables[name] = value;
        }

        int startedCommands = 0;
        DifferentialCase differentialCase = new(["data"], arguments) { Environment = variables, ComparesWrittenFiles = true };
        DifferentialOutcome outcome = await RunCaseAsync(context, differentialCase, folder => startedCommands = CountStartedCommands(folder));
        return (AssertIsMatch(differentialCase, outcome), startedCommands);
    }

    /// <summary>
    /// Compares the two programs beside files and with environment variables of the case's own, and gives what their commands appended
    /// to <c>../started.txt</c>: one line per command that ran.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="standardInput">The text both programs read, as UTF-8.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals, and how many lines the commands of both programs wrote.</returns>
    public static async Task<(ProcessResult Result, int StartedCommands)> AssertMatchesOnFilesCountingStartedCommandsAsync(
        TestContext context, FixtureTreeBuilder files, IReadOnlyDictionary<string, string?> environment, string standardInput, params string[] arguments)
    {
        int startedCommands = 0;
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            StandardInput = Encoding.UTF8.GetBytes(standardInput),
            Environment = NeutralEnvironmentWith(environment),
            ComparesWrittenFiles = true,
        };
        DifferentialOutcome outcome = await RunCaseAsync(context, differentialCase, folder => startedCommands = CountStartedCommands(folder), files);
        return (AssertIsMatch(differentialCase, outcome), startedCommands);
    }

    /// <summary>Compares the two programs, each reading the given text from standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="standardInput">The text both programs read, as UTF-8.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static Task<ProcessResult> AssertMatchesWithInputAsync(TestContext context, string standardInput, params string[] arguments) =>
        AssertCaseMatchesAsync(context, new DifferentialCase(["data"], arguments)
        {
            StandardInput = Encoding.UTF8.GetBytes(standardInput),
            Environment = NeutralEnvironment,
        });

    /// <summary>Compares the two programs beside files of the case's own, each reading the given bytes from standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="standardInput">The bytes both programs read.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesOnFilesAsync(TestContext context, FixtureTreeBuilder files, byte[] standardInput, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments) { StandardInput = standardInput, Environment = NeutralEnvironment };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files));
    }

    /// <summary>Compares the two programs beside files of the case's own, and also the files each leaves, with a runner that may prepare and tidy each run.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="runner">Runs both programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesWithWrittenFilesAsync(TestContext context, FixtureTreeBuilder files, IProcessRunner runner, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments) { Environment = NeutralEnvironment, ComparesWrittenFiles = true };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files, runner: runner));
    }

    /// <summary>
    /// Compares the two programs beside files and with environment variables of the case's own, and also the files each leaves, with a runner that may start
    /// them in its own way.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="runner">Runs both programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesWithWrittenFilesAsync(
        TestContext context, FixtureTreeBuilder files, IReadOnlyDictionary<string, string?> environment, IProcessRunner runner, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments) { Environment = NeutralEnvironmentWith(environment), ComparesWrittenFiles = true };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files, runner: runner));
    }

    /// <summary>
    /// Compares the two programs beside files of the case's own, and also the files each leaves, with mlr on one processor, where it gives one answer to a
    /// command line it answers now one way, now another on more (ADR-0576). A test that calls this does not run beside others
    /// (<see cref="OneProcessorUpstreamRunner" />).
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesMlrOnOneProcessorAsync(TestContext context, FixtureTreeBuilder files, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            Environment = NeutralEnvironment,
            ComparesWrittenFiles = true,
            UpstreamGaveNoAnswer = result =>
            {
                bool countedElsewhere = IsOtherBatchCount(Encoding.UTF8.GetString(result.StandardOutput.Span));
                if (countedElsewhere)
                {
                    context.WriteLine($"mlr itself counted to another batch: mlr {string.Join(' ', arguments)}");
                }

                return countedElsewhere;
            },
        };
        OneProcessorUpstreamRunner runner = new(FindMlrOrEndInconclusive(), new ChildProcessRunner());
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files, runner: runner));
    }

    /// <summary>
    /// Tells whether the last line of an output is the count of some whole batches of 500 records, but not of two, which is where mlr 6.24.0 on one processor
    /// ends <c>seqgen</c> after <c>head</c> in all but about one run in a thousand (ADR-0576). The count is what the line holds, or what it holds before its
    /// first colon.
    /// </summary>
    /// <param name="output">The output.</param>
    /// <returns>True for another batch.</returns>
    public static bool IsOtherBatchCount(string output)
    {
        string lastLine = output.TrimEnd('\n').Split('\n')[^1].Split(':')[0];
        return int.TryParse(lastLine, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count > 0 && count % 500 == 0 && count != 1000;
    }

    /// <summary>
    /// Compares the two programs as <see cref="AssertMatchesWithWrittenFilesAsync(TestContext, FixtureTreeBuilder, IProcessRunner, string[])" />, for a chain
    /// that mlr 6.24.0 itself sometimes deadlocks on: a run of mlr that <see cref="IsMlrDeadlock" /> recognises is written to the test's output and repeated,
    /// up to <see cref="DifferentialHarness.UpstreamRunLimit" /> runs. When mlr deadlocks in all of them, the test fails.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="runner">Runs both programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesRepeatingMlrDeadlocksAsync(TestContext context, FixtureTreeBuilder files, IProcessRunner runner, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            Environment = NeutralEnvironment,
            ComparesWrittenFiles = true,
            UpstreamGaveNoAnswer = result =>
            {
                bool isDeadlock = IsMlrDeadlock(result);
                if (isDeadlock)
                {
                    context.WriteLine($"mlr itself deadlocked and gave no answer: mlr {string.Join(' ', arguments)}");
                }

                return isDeadlock;
            },
        };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files, runner: runner));
    }

    /// <summary>
    /// Compares the two programs where mlr 6.24.0 now and then leaves the rest of an input unread once <c>head</c> is done, and so gives a smaller number than it
    /// nearly always gives (ADR-0345). Such a run of mlr is written to the test's output and repeated, up to <see cref="DifferentialHarness.UpstreamRunLimit" />
    /// runs; when mlr stops early in all of them, the test fails. snip runs once and has to give the whole number.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="records">How many records the input has: both programs print this number and nothing else.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>A task that ends when the comparison has.</returns>
    public static async Task AssertBothCountEveryRecordAsync(
        TestContext context, FixtureTreeBuilder files, IReadOnlyDictionary<string, string?> environment, int records, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            Environment = NeutralEnvironmentWith(environment),
            UpstreamGaveNoAnswer = result =>
            {
                bool stoppedEarly = result.ExitCode == 0 && IsPartOf(records, Encoding.UTF8.GetString(result.StandardOutput.Span));
                if (stoppedEarly)
                {
                    context.WriteLine($"mlr itself stopped early: {Encoding.UTF8.GetString(result.StandardOutput.Span)}");
                }

                return stoppedEarly;
            },
        };
        ProcessResult result = AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files));
        Assert.AreEqual($"{records}\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    /// <summary>
    /// Compares the two programs where mlr 6.24.0 fills a command's pipe to its last byte and Linux may, now and then, give it a smaller
    /// pipe, so that it fails with a broken pipe (ADR-0461). Such a run of mlr is written to the test's output and repeated, up to
    /// <see cref="DifferentialHarness.UpstreamRunLimit" /> runs; when mlr fails so in all of them, the test fails. snip runs once and has
    /// to give mlr's other answer.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="brokenPipe">What mlr writes to standard error then.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesRepeatingMlrBrokenPipesAsync(
        TestContext context, IReadOnlyDictionary<string, string?> environment, string brokenPipe, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            Environment = NeutralEnvironmentWith(environment),
            UpstreamGaveNoAnswer = result =>
            {
                bool isBroken = result.ExitCode == 1 && Encoding.UTF8.GetString(result.StandardError.Span) == brokenPipe;
                if (isBroken)
                {
                    context.WriteLine($"mlr itself got a broken pipe: mlr {string.Join(' ', arguments)}");
                }

                return isBroken;
            },
        };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase));
    }

    /// <summary>
    /// Compares the two programs where mlr 6.24.0, which reads, evaluates and writes in goroutines of their own, now and then answers a failing command line
    /// in another way than it nearly always does (ADR-0585, ADR-0586). A run of mlr that <paramref name="isOtherAnswer" /> recognises is written to the test's
    /// output and repeated, up to <see cref="DifferentialHarness.UpstreamRunLimit" /> runs; when mlr gives such an answer in all of them, the test fails. snip
    /// runs once and has to give mlr's usual answer.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="standardInput">The text both programs read, as UTF-8.</param>
    /// <param name="isOtherAnswer">Tells whether a run of mlr gave a known other answer.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>mlr's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesRepeatingOtherMlrAnswersAsync(
        TestContext context, FixtureTreeBuilder files, string standardInput, Func<ProcessResult, bool> isOtherAnswer, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments)
        {
            StandardInput = Encoding.UTF8.GetBytes(standardInput),
            Environment = NeutralEnvironment,
            UpstreamGaveNoAnswer = result =>
            {
                bool isOther = isOtherAnswer(result);
                if (isOther)
                {
                    context.WriteLine($"mlr itself gave another answer: mlr {string.Join(' ', arguments)}{Environment.NewLine}{Encoding.UTF8.GetString(result.StandardError.Span)}");
                }

                return isOther;
            },
        };
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase, fixture: files));
    }

    /// <summary>Tells whether a run failed with exit code 1 and exactly the given standard output and standard error.</summary>
    /// <param name="result">What the run gave.</param>
    /// <param name="output">All of standard output.</param>
    /// <param name="error">All of standard error.</param>
    /// <returns>True for that answer.</returns>
    public static bool IsFailure(ProcessResult result, string output, string error) =>
        result.ExitCode == 1
        && Encoding.UTF8.GetString(result.StandardOutput.Span) == output
        && Encoding.UTF8.GetString(result.StandardError.Span) == error;

    /// <summary>
    /// Tells whether a run is one of mlr 6.24.0's other answers to an assertion that fails after much output, where it nearly always writes nothing to standard
    /// output and <paramref name="usualError" /> to standard error: the run ends with exit code 1 and writes no message, or one of
    /// <paramref name="otherErrors" />, or some whole blocks of 4096 bytes of the output it otherwise loses (ADR-0586).
    /// </summary>
    /// <param name="result">What the run gave.</param>
    /// <param name="usualError">All of standard error as mlr nearly always writes it.</param>
    /// <param name="otherErrors">The messages of the other records mlr may name.</param>
    /// <returns>True for another answer; false for the usual one and for anything unknown.</returns>
    public static bool IsOtherLostAssertionAnswer(ProcessResult result, string usualError, params string[] otherErrors)
    {
        string error = Encoding.UTF8.GetString(result.StandardError.Span);
        bool knownError = error.Length == 0 || error == usualError || otherErrors.Contains(error);
        bool usual = result.StandardOutput.IsEmpty && error == usualError;
        return result.ExitCode == 1 && knownError && !usual && result.StandardOutput.Length % 4096 == 0;
    }

    /// <summary>
    /// Tells whether an output is the count of some whole batches of 500 records, but not of all records.
    /// </summary>
    /// <param name="records">The number of all records.</param>
    /// <param name="output">The output.</param>
    /// <returns>True for a smaller count.</returns>
    public static bool IsPartOf(int records, string output) =>
        output.EndsWith('\n')
        && int.TryParse(output.AsSpan(0, output.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int count)
        && count > 0 && count < records && count % 500 == 0;

    /// <summary>
    /// Tells whether a run ended in the Go runtime's deadlock report and nothing else: exit code 2, nothing on standard output, and the report as the first
    /// line of standard error.
    /// </summary>
    /// <param name="result">What the run gave.</param>
    /// <returns>True for a deadlock.</returns>
    public static bool IsMlrDeadlock(ProcessResult result) =>
        result.ExitCode == 2 && result.StandardOutput.IsEmpty && result.StandardError.Span.StartsWith("fatal error: all goroutines are asleep - deadlock!\n"u8);

    /// <summary>
    /// Compares the two programs where mlr panics while it reads the given text: exit code 2, standard output and the first
    /// line of standard error are the same. The goroutine trace after that line differs on every run and snip leaves it out (ADR-0124).
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="standardInput">The text both programs read, as UTF-8.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>A task that ends when the comparison has.</returns>
    public static async Task AssertPanicsAlikeAsync(TestContext context, string standardInput, params string[] arguments)
    {
        DifferentialOutcome outcome = await RunCaseAsync(context, new DifferentialCase(["data"], arguments)
        {
            StandardInput = Encoding.UTF8.GetBytes(standardInput),
            Environment = NeutralEnvironment,
        });
        string panic = Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span);
        Assert.StartsWith("panic: ", panic);
        Assert.AreEqual((2, 2), (outcome.Upstream.ExitCode, outcome.Snip.ExitCode));
        Assert.AreEqual(Encoding.UTF8.GetString(outcome.Upstream.StandardOutput.Span), Encoding.UTF8.GetString(outcome.Snip.StandardOutput.Span));
        Assert.AreEqual(panic[..(panic.IndexOf('\n', StringComparison.Ordinal) + 1)], Encoding.UTF8.GetString(outcome.Snip.StandardError.Span));
    }

    /// <summary>
    /// Compares the two programs where mlr panics over its arguments: exit code 2, standard output, and standard error up to the goroutine trace, which
    /// snip leaves out (ADR-0124), are the same.
    /// </summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="files">The files both programs run beside, instead of the usual ones.</param>
    /// <param name="environment">The variables set over the neutral ones, or removed where the value is null.</param>
    /// <param name="runner">Runs both programs.</param>
    /// <param name="arguments">The arguments after <c>mlr</c> or <c>snip data</c>.</param>
    /// <returns>A task that ends when the comparison has.</returns>
    public static async Task AssertPanicsAlikeAsync(
        TestContext context, FixtureTreeBuilder files, IReadOnlyDictionary<string, string?> environment, IProcessRunner runner, params string[] arguments)
    {
        DifferentialCase differentialCase = new(["data"], arguments) { Environment = NeutralEnvironmentWith(environment) };
        DifferentialOutcome outcome = await RunCaseAsync(context, differentialCase, fixture: files, runner: runner);
        string error = Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span);
        int trace = error.IndexOf("\n\ngoroutine ", StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, trace, $"mlr did not panic: {error}");
        Assert.AreEqual((2, 2), (outcome.Upstream.ExitCode, outcome.Snip.ExitCode));
        Assert.AreEqual(Encoding.UTF8.GetString(outcome.Upstream.StandardOutput.Span), Encoding.UTF8.GetString(outcome.Snip.StandardOutput.Span));
        Assert.AreEqual(error[..(trace + 1)], Encoding.UTF8.GetString(outcome.Snip.StandardError.Span));
    }

    /// <summary>Finds the pinned mlr, or ends the test Inconclusive where it is not installed.</summary>
    /// <returns>The path of mlr.</returns>
    public static string FindMlrOrEndInconclusive()
    {
        string? mlrPath = UpstreamEnvironment.Find("Miller", Environment.GetEnvironmentVariable);
        if (mlrPath is null)
        {
            Assert.Inconclusive($"The pinned mlr is not installed: set {UpstreamEnvironment.VariableName("Miller")} with Set-DifferentialEnvironment.ps1.");
        }

        return mlrPath;
    }

    private static Dictionary<string, string?> NeutralEnvironmentWith(IReadOnlyDictionary<string, string?> environment)
    {
        Dictionary<string, string?> variables = new(NeutralEnvironment);
        foreach ((string name, string? value) in environment)
        {
            variables[name] = value;
        }

        return variables;
    }

    private static int CountStartedCommands(string folder)
    {
        string path = Path.Combine(folder, "started.txt");
        return File.Exists(path) ? File.ReadAllLines(path).Length : 0;
    }

    private static async Task<ProcessResult> AssertCaseMatchesAsync(TestContext context, DifferentialCase differentialCase)
    {
        return AssertIsMatch(differentialCase, await RunCaseAsync(context, differentialCase));
    }

    private static ProcessResult AssertIsMatch(DifferentialCase differentialCase, DifferentialOutcome outcome)
    {
        Assert.IsTrue(outcome.IsMatch, $"mlr {string.Join(' ', differentialCase.Arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        return outcome.Upstream;
    }

    private static async Task<DifferentialOutcome> RunCaseAsync(TestContext context, DifferentialCase differentialCase, Action<string>? inspectFolder = null, FixtureTreeBuilder? fixture = null, IProcessRunner? runner = null)
    {
        string mlrPath = FindMlrOrEndInconclusive();

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-miller-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(runner ?? new ChildProcessRunner(), mlrPath, SnipExecutablePath)
                .RunAsync(differentialCase, fixture ?? Fixture, Path.Combine(temporary.FullName, "fixture"), context.CancellationToken);
            inspectFolder?.Invoke(temporary.FullName);
            return outcome;
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
