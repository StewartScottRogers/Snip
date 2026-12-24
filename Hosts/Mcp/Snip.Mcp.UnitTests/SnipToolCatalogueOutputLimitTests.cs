using System.Text;
using System.Text.Json;
using Snip.Command.Abstractions;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>A call whose command writes more than one call returns is stopped, however it writes and whatever it catches (ADR-0348).</summary>
[TestClass]
public sealed class SnipToolCatalogueOutputLimitTests
{
    private const string Endless = "endless ";

    private static readonly Dictionary<string, Action<TextWriter>> s_writes = new()
    {
        ["char"] = writer => writer.Write('a'),
        ["string"] = writer => writer.Write(Endless),
        ["char array"] = writer => writer.Write(Endless.ToCharArray()),
        ["part of a char array"] = writer => writer.Write(Endless.ToCharArray(), 1, 3),
        ["span"] = writer => writer.Write(Endless.AsSpan()),
        ["string builder"] = writer => writer.Write(new StringBuilder(Endless)),
        ["number"] = writer => writer.Write(12345),
        ["format"] = writer => writer.Write("{0}-{1}", 1, 2),
        ["empty line"] = writer => writer.WriteLine(),
        ["line"] = writer => writer.WriteLine(Endless),
        ["line from a span"] = writer => writer.WriteLine(Endless.AsSpan()),
        ["line from a string builder"] = writer => writer.WriteLine(new StringBuilder(Endless)),
        ["asynchronous char"] = writer => writer.WriteAsync('a').GetAwaiter().GetResult(),
        ["asynchronous string"] = writer => writer.WriteAsync(Endless).GetAwaiter().GetResult(),
        ["asynchronous memory"] = writer => writer.WriteAsync(Endless.AsMemory()).GetAwaiter().GetResult(),
        ["asynchronous line"] = writer => writer.WriteLineAsync(Endless).GetAwaiter().GetResult(),
        ["asynchronous string builder"] = writer => writer.WriteAsync(new StringBuilder(Endless)).GetAwaiter().GetResult(),
    };

    public required TestContext TestContext { get; set; }

    public static IEnumerable<object[]> WaysToWrite => s_writes.Keys.Select(way => new object[] { way });

    [TestMethod]
    [DataRow(false, DisplayName = "standard output")]
    [DataRow(true, DisplayName = "standard error")]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void CallTool_CommandWritesWithoutEnd_IsStoppedAtTheLimitWithAnErrorThatNamesIt(bool toStandardError)
    {
        long written = 0;
        FakeCommand command = new((_, invocation) =>
        {
            for (TextWriter writer = toStandardError ? invocation.Error : invocation.Output; ; written += Endless.Length)
            {
                writer.Write(Endless);
            }
        });

        SnipToolResult? result = Call(new SnipToolCatalogue([command]));

        Assert.AreEqual(new SnipToolResult(SnipExitCodes.UsageError, string.Empty, TooLong("snip_sample", "500,000"), IsError: true), result);
        Assert.AreEqual(500_000, written);
    }

    [TestMethod]
    [DynamicData(nameof(WaysToWrite))]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void CallTool_EveryWayToWriteWithoutEnd_IsStopped(string way)
    {
        FakeCommand command = new((_, invocation) =>
        {
            while (true)
            {
                s_writes[way](invocation.Output);
            }
        });

        AssertStopped(Call(new SnipToolCatalogue([command], maximumOutputLength: 100)));
    }

    [TestMethod]
    [DataRow(6, 4, false, DisplayName = "both streams together at the limit")]
    [DataRow(6, 5, true, DisplayName = "both streams together one over it")]
    [DataRow(10, 0, false, DisplayName = "standard output at the limit")]
    [DataRow(11, 0, true, DisplayName = "standard output one over it")]
    [DataRow(0, 11, true, DisplayName = "standard error one over it")]
    public void CallTool_OutputHeldBackAndWrittenAtOnce_IsReturnedWholeUpToTheLimit(int outputLength, int errorLength, bool isStopped)
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Output.Write(new string('o', outputLength));
            invocation.Error.Write(new string('e', errorLength));
            return 3;
        });

        SnipToolResult? result = Call(new SnipToolCatalogue([command], maximumOutputLength: 10));

        SnipToolResult whole = new(3, new string('o', outputLength), new string('e', errorLength), IsError: false);
        SnipToolResult stopped = new(SnipExitCodes.UsageError, string.Empty, TooLong("snip_sample", "10"), IsError: true);
        Assert.AreEqual(isStopped ? stopped : whole, result);
    }

    [TestMethod]
    public void CallTool_CommandCatchesTheExceptionAndSucceeds_IsStillAnErrorAndItsLaterWritesAddNothing()
    {
        int refusedWrites = 0;
        FakeCommand command = new((_, invocation) =>
        {
            for (int write = 0; write < 100; write++)
            {
                try
                {
                    (write % 2 == 0 ? invocation.Output : invocation.Error).Write(write == 50 ? string.Empty : "abc");
                }
                catch (Exception)
                {
                    refusedWrites++;
                }
            }

            return 0;
        });

        SnipToolResult? result = Call(new SnipToolCatalogue([command], maximumOutputLength: 10));

        AssertStopped(result);
        Assert.AreEqual(97, refusedWrites);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void CallTool_CommandSwallowsTheExceptionAndRunsUntilCancelled_IsCancelled()
    {
        FakeCommand command = new((_, invocation) =>
        {
            // A thread of its own: a write that waited for a busy thread pool came after the test's time limit had cancelled the call.
            bool isSwallowed = false;
            Thread writing = new(() =>
            {
                try
                {
                    invocation.Output.Write("more than ten characters");
                }
                catch (OutputLimitPassedException)
                {
                    isSwallowed = true;
                }
            });
            writing.Start();
            invocation.Cancellation.WaitHandle.WaitOne();
            writing.Join();
            return isSwallowed ? 0 : 1;
        });

        AssertStopped(Call(new SnipToolCatalogue([command], maximumOutputLength: 10)));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void CallTool_ThreadsWriteToBothStreamsWithoutEnd_AreAllStopped()
    {
        int stoppedThreads = 0;
        FakeCommand command = new((_, invocation) =>
        {
            Thread[] threads = [.. new[] { invocation.Output, invocation.Error }.Select(writer => new Thread(() =>
            {
                try
                {
                    while (true)
                    {
                        writer.Write(Endless);
                    }
                }
                catch (OutputLimitPassedException)
                {
                    Interlocked.Increment(ref stoppedThreads);
                }
            }))];
            Array.ForEach(threads, thread => thread.Start());
            Array.ForEach(threads, thread => thread.Join());
            return 0;
        });

        AssertStopped(Call(new SnipToolCatalogue([command], maximumOutputLength: 100_000)));
        Assert.AreEqual(2, stoppedThreads);
    }

    [TestMethod]
    public void CallTool_CommandFailsWithinTheLimit_ThrowsTheCommandsException()
    {
        FakeCommand command = new((_, invocation) =>
        {
            invocation.Output.Write("abc");
            throw new IOException("a fault in the command");
        });

        Assert.ThrowsExactly<IOException>(() => Call(new SnipToolCatalogue([command], maximumOutputLength: 3)));
    }

    // Every port, as the server serves it: none keeps the exception to itself, and none is changed for its next call.
    [TestMethod]
    [DataRow("find", new[] { "a", "DIRECTORY" }, "")]
    [DataRow("find", new[] { "--help" }, "")]
    [DataRow("search", new[] { "alpha", "DIRECTORY" }, "")]
    [DataRow("search", new[] { "-j4", "--json", "alpha", "DIRECTORY" }, "")]
    [DataRow("search", new[] { "--files", "DIRECTORY" }, "")]
    [DataRow("fuzzy", new[] { "--filter", "a" }, "alpha\nbeta\n")]
    [DataRow("duplicates", new[] { "FILE", "COPY" }, "")]
    [DataRow("disk", new[] { "-n", "-p", "DIRECTORY" }, "")]
    [DataRow("disk", new[] { "-n", "-p", "-o", "-", "DIRECTORY" }, "")]
    [DataRow("list", new[] { "-1", "DIRECTORY" }, "")]
    [DataRow("list", new[] { "--tree", "DIRECTORY" }, "")]
    [DataRow("view", new[] { "FILE" }, "")]
    [DataRow("view", new[] { "--color=always", "--style=full", "FILE" }, "")]
    [DataRow("csv", new[] { "csvcut", "-c", "1" }, "a,b\n1,2\n3,4\n")]
    [DataRow("csv", new[] { "csvsql", "--query", "select a from stdin" }, "a,b\n1,2\n3,4\n")]
    [DataRow("json", new[] { "." }, "[1,2,3]")]
    [DataRow("json", new[] { "-n", "\"alpha\"|debug|empty" }, "")]
    [DataRow("json", new[] { "-n", "try range(100) catch 1" }, "")]
    [DataRow("data", new[] { "--icsv", "--ojson", "cat" }, "a,b\n1,2\n3,4\n")]
    [DataRow("data", new[] { "--icsv", "--oxtab", "put", "print $a; eprint $b" }, "a,b\n1,2\n3,4\n")]
    [DataRow("data", new[] { "-n", "put", "end{for(i=0;i<9;i+=1){dump {\"a\":i}}}" }, "")]
    [DataRow("data", new[] { "--version" }, "")]
    public void CallTool_EveryPortPassesTheLimit_IsStoppedAndTheNextCallAnswersInFull(string name, string[] arguments, string standardInput)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-mcp-limit-");
        try
        {
            string file = Path.Join(directory.FullName, "alpha.txt");
            string copy = Path.Join(directory.FullName, "alpha-copy.txt");
            File.WriteAllText(file, "alpha\nalphabet\n");
            File.WriteAllText(copy, "alpha\nalphabet\n");
            string[] commandLine = [.. arguments.Select(argument => argument switch { "DIRECTORY" => directory.FullName, "FILE" => file, "COPY" => copy, _ => argument })];
            JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(commandLine)}},"standardInput":{{JsonSerializer.Serialize(standardInput)}}}""");

            SnipToolResult? stopped = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects, maximumOutputLength: 5).CallTool($"snip_{name}", call, TestContext.CancellationToken);
            SnipToolResult? next = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool($"snip_{name}", call, TestContext.CancellationToken);

            Assert.AreEqual(new SnipToolResult(SnipExitCodes.UsageError, string.Empty, TooLong($"snip_{name}", "5"), IsError: true), stopped);
            Assert.IsNotNull(next);
            Assert.IsFalse(next.IsError);
            Assert.AreEqual(0, next.ExitCode, next.StandardError);
            Assert.IsGreaterThan(5, next.StandardOutput.Length + next.StandardError.Length);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static string TooLong(string tool, string limit) =>
        $"{tool}: stopped, because the command wrote more than {limit} characters to standard output and standard error together, the most one call returns. None of its output is returned. Ask for less, such as fewer files, a narrower pattern, fewer fields or a maximum number of results, or run snip at the command line.";

    private static void AssertStopped(SnipToolResult? result)
    {
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(string.Empty, result.StandardOutput);
        StringAssert.StartsWith(result.StandardError, "snip_sample: stopped, because the command wrote more than ");
    }

    private SnipToolResult? Call(SnipToolCatalogue catalogue) => catalogue.CallTool("snip_sample", default, TestContext.CancellationToken);
}
