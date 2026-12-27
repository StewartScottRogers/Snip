using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>A listing goes out while it is made, so that what it needs does not grow with its length (ADR-0363).</summary>
[TestClass]
public sealed class GduListingOutputTests
{
    private const int MostHeldBeforeALine = 16 * 1024;

    // The most directories inside each other that -f reads (ADR-0261).
    private const int DeepestImport = 9_997;

    // What one MCP call returns at most (ADR-0348).
    private const int McpLimit = 500_000;

    [TestMethod]
    [DataRow("--depth", "99999", 1)]
    [DataRow("--top", "5000", 0)]
    public void Run_ManyShortLines_WritesWholeLinesManyAtATime(string option, string value, int rootLines)
    {
        RecordingWriter output = new(_ => { });

        int exitCode = Run(FilesInOneDirectory(5_000), output, CancellationToken.None, "-npa", "--no-prefix", option, value, "-f", "-");

        string text = string.Concat(output.Writes);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(5_000 + rootLines, text.Count(character => character == '\n'));
        Assert.IsTrue(output.Writes.TrueForAll(write => write.EndsWith('\n')));
        Assert.IsLessThanOrEqualTo(1 + (text.Length / MostHeldBeforeALine), output.Writes.Count);
        Assert.IsGreaterThan(1, output.Writes.Count);
    }

    [TestMethod]
    public void Run_DepthOfNestedDirectories_PrintsEveryPathWhole()
    {
        RecordingWriter output = new(_ => { });

        Run(NestedDirectories(300), output, CancellationToken.None, "-npa", "--no-prefix", "--depth", "99999", "-f", "-");

        // As gdu lists them: an empty directory of no size of its own counts 512 bytes.
        IEnumerable<string> expected = Enumerable.Range(1, 300).Select(depth => "      512 " + string.Concat(Enumerable.Repeat("/d", depth)) + "\n");
        Assert.AreEqual(string.Concat(expected), string.Concat(output.Writes));
    }

    // The whole listing is 100 million characters; the thread's stack is a quarter of the usual smallest one.
    [TestMethod]
    public void Run_OutputLimitPassedInAListingFarLongerThanItsTree_StopsThereHavingMadeLittle()
    {
        int written = 0;
        RecordingWriter output = new(write =>
        {
            written += write.Length;
            if (written > McpLimit)
            {
                throw new InvalidOperationException("limit");
            }
        });
        string export = NestedDirectories(DeepestImport);
        Exception? thrown = null;
        long allocated = 0;
        Thread thread = new(
            () =>
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                thrown = Assert.ThrowsExactly<InvalidOperationException>(() => Run(export, output, CancellationToken.None, "-np", "--depth", "99999", "-f", "-"));
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            },
            256 * 1024);

        thread.Start();
        thread.Join();

        Assert.AreEqual("limit", thrown?.Message);
        Assert.IsLessThan(McpLimit + (2 * MostHeldBeforeALine), written);
        Assert.IsLessThan(40_000_000L, allocated);
    }

    [TestMethod]
    [DataRow("--depth", "99999")]
    [DataRow("--top", "5000")]
    public void Run_CancelledWhileItLists_StopsBeforeTheNextLine(string option, string value)
    {
        using CancellationTokenSource cancelling = new();
        RecordingWriter output = new(_ => cancelling.Cancel());

        Assert.ThrowsExactly<OperationCanceledException>(
            () => Run(FilesInOneDirectory(5_000), output, cancelling.Token, "-np", option, value, "-f", "-"));

        Assert.HasCount(1, output.Writes);
    }

    // A tree with no files gives --top no line to stop before, so only the look for the files can stop the run.
    [TestMethod]
    public void Run_CancelledWhileItLooksForTheLargestFiles_Stops()
    {
        using CancellationTokenSource cancelling = new();
        cancelling.Cancel();
        RecordingWriter output = new(_ => { });

        Assert.ThrowsExactly<OperationCanceledException>(
            () => Run(NestedDirectories(2), output, cancelling.Token, "-np", "--top", "5", "-f", "-"));
    }

    private static int Run(string export, RecordingWriter output, CancellationToken cancellation, params string[] arguments)
    {
        using StringReader input = new(export);
        return new GduTestMachine().Command().Run(new SnipInvocation(arguments, input, output, TextWriter.Null, cancellation));
    }

    private static string FilesInOneDirectory(int count) =>
        Export("[{\"name\":\"/d\"}" + string.Concat(Enumerable.Range(0, count).Select(index => $",{{\"name\":\"f{index}\",\"asize\":{index}}}")) + "]");

    private static string NestedDirectories(int count) =>
        Export("[{\"name\":\"/d\"}" + string.Concat(Enumerable.Repeat(",[{\"name\":\"d\"}", count - 1)) + new string(']', count));

    private static string Export(string tree) => "[1,2,{\"progname\":\"gdu\"}," + tree + "]";
}
