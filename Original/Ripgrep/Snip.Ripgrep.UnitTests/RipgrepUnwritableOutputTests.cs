using Snip.Command.Abstractions;
using Snip.StandardStreams;

namespace Snip.Ripgrep;

/// <summary>
/// Pins what <c>snip search</c> does when standard output cannot be written, as on a full disk (ADR-0599). What is reported, what
/// is quiet and each exit code were measured on rg 16.0.0 with standard output on <c>/dev/full</c>. The system's words for error 28
/// differ by platform, so only the number is pinned.
/// </summary>
[TestClass]
public sealed class RipgrepUnwritableOutputTests : IDisposable
{
    private static readonly string Large = string.Concat(Enumerable.Repeat("a hello line with padding\n", 1_000));

    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("a many")]
    [DataRow("-c a many")]
    [DataRow("--json a many")]
    [DataRow("--stats a many")]
    public void Run_SeveralThreads_ReportEveryFileAndExit2(string arguments)
    {
        WriteSmallFiles();

        (int exitCode, string error) = RunOnFullDisk(arguments);

        Assert.AreEqual(2, exitCode);
        CollectionAssert.AreEqual(
            new[] { "x1", "x2", "x3" },
            error.TrimEnd('\n').Split('\n').Select(line => line[..line.IndexOf(": ", 4, StringComparison.Ordinal)][^2..]).Order(StringComparer.Ordinal).ToArray());
    }

    [TestMethod]
    [DataRow("-j1 a many", 0)]
    [DataRow("-j1 --stats a many", 0)]
    [DataRow("-j1 --stats zzz many", 1)]
    [DataRow("-q a many", 0)]
    public void Run_NothingToWriteBeforeTheEnd_IsQuiet(string arguments, int exitCode)
    {
        WriteSmallFiles();

        Assert.AreEqual((exitCode, string.Empty), RunOnFullDisk(arguments));
    }

    [TestMethod]
    [DataRow("a large.txt")]
    [DataRow("--line-buffered a large.txt")]
    [DataRow("--json a large.txt")]
    public void Run_OneLargeFile_ReportsItAndExits2(string arguments)
    {
        fixture.Write("large.txt", Large);

        (int exitCode, string error) = RunOnFullDisk(arguments);

        AssertOneError("rg: large.txt: ", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_OneThread_GoesOnToTheNextFileAndKeepsWhatFits()
    {
        fixture.Write("sorted/a", Large);
        fixture.Write("sorted/b", Large);
        // Lines of 26 bytes leave 2 of rg's 8192 free, which the last file's line fits.
        fixture.Write("sorted/c", "a\n");

        (int exitCode, string error) = RunOnFullDisk("-I --sort path a sorted");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(2, error.Count(character => character == '\n'));
        Assert.DoesNotContain("c: ", error);
    }

    [TestMethod]
    public void Run_NoMessages_Exits2WithoutAWord()
    {
        WriteSmallFiles();

        Assert.AreEqual((2, string.Empty), RunOnFullDisk("--no-messages a many"));
    }

    [TestMethod]
    [DataRow("--files many")]
    [DataRow("--files --no-messages many")]
    public void Run_ListLongerThanABlock_SaysSoOnceEvenUnderNoMessages(string arguments)
    {
        foreach (int file in Enumerable.Range(0, 300))
        {
            fixture.Write($"many/a-file-with-a-rather-long-name-{file}", "a\n");
        }

        (int exitCode, string error) = RunOnFullDisk(arguments);

        AssertOneError("rg: ", error);
        Assert.DoesNotContain("many", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_ListThatFitsInABlock_IsQuiet()
    {
        WriteSmallFiles();

        Assert.AreEqual((0, string.Empty), RunOnFullDisk("--files many"));
    }

    [TestMethod]
    public void Run_TypeList_IsQuiet() => Assert.AreEqual((0, string.Empty), RunOnFullDisk("--type-list"));

    [TestMethod]
    public void Run_GeneratedText_LeavesTheFailureToTheHost() =>
        Assert.ThrowsExactly<OutputWriteFailedException>(() => RunOnFullDisk("--generate man"));

    private static void AssertOneError(string start, string error)
    {
        StringAssert.StartsWith(error, start);
        StringAssert.EndsWith(error, "(os error 28)\n");
        Assert.AreEqual(1, error.Count(character => character == '\n'));
    }

    private void WriteSmallFiles()
    {
        foreach (string name in (string[])["x1", "x2", "x3"])
        {
            fixture.Write("many/" + name, "a\n");
        }
    }

    private (int ExitCode, string Error) RunOnFullDisk(string arguments)
    {
        // Not disposed: a writer would try again to write what it could not.
        StreamWriter output = new(new FullDisk()) { AutoFlush = true };
        using StringWriter error = new();
        int exitCode = new RipgrepCommand(() => fixture.Environment).Run(new SnipInvocation(arguments.Split(' '), TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, error.ToString());
    }

    private sealed class FullDisk : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (!buffer.IsEmpty)
            {
                throw new OutputWriteFailedException("No space left on device", 28);
            }
        }
    }
}
