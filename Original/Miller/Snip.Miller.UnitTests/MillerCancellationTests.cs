using System.IO.Pipes;
using Snip.Command.Abstractions;
using Snip.Miller.Records;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// Runs that are cancelled (ADR-0381). Most are cancelled by something the run itself reaches: the input, the output or a verb of the
/// test's own. So no test depends on time; the limits only end one that fails. Child processes are in
/// Snip.Conformance.Miller.IntegrationTests.
/// </summary>
[TestClass]
public sealed class MillerCancellationTests
{
    /// <summary>For one that does not stop. Every run here would go on for hours.</summary>
    private const int Limit = 120_000;

    private string directory = string.Empty;

    public required TestContext TestContext { get; init; }

    [TestInitialize]
    public void CreateDirectory() => this.directory = Directory.CreateTempSubdirectory("snip-miller-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(this.directory, recursive: true);

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("cat")]
    [DataRow("nothing")]
    [DataRow("tac")]
    [DataRow("put", "$y = $x . 1")]
    [DataRow("filter", "false")]
    [DataRow("fill-down", "-a", "-f", "x")]
    public void Run_InputWithoutEnd_Stops(params string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        using EndlessText input = new("x=1\n", cancelling);

        AssertCancelled(new FakeMillerSystem(), arguments, input, TextWriter.Null, cancelling);
    }

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("--inidx")]
    [DataRow("--icsv")]
    [DataRow("--ijson")]
    [DataRow("--ixtab")]
    [DataRow("--idkvp")]
    public void Run_OneLineWithoutEnd_Stops(string format)
    {
        using CancellationTokenSource cancelling = new();
        using EndlessText input = new(" ", cancelling);

        AssertCancelled(new FakeMillerSystem(), [format, "cat"], input, TextWriter.Null, cancelling);
    }

    [TestMethod]
    [Timeout(Limit)]
    [DataRow("seqgen", "--start", "1", "--stop", "1000000000000000")]
    [DataRow("--igen", "--gen-stop", "1000000000000000", "cat")]
    public void Run_RecordsWithoutEnd_Stops(params string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        using CancellingWriter output = new(cancelling);

        AssertCancelled(new FakeMillerSystem(), arguments, TextReader.Null, output, cancelling);

        Assert.AreEqual(1, output.Writes);
    }

    /// <summary>The verb before is the one that cancels, at the end of the stream, so the work of the verb after it is all that is left.</summary>
    [TestMethod]
    [Timeout(Limit)]
    [DataRow("bootstrap-ci", "-f", "a", "-n", "2000000000")]
    [DataRow("bootstrap", "-n", "2000000000")]
    [DataRow("put", "end{while(true){}}")]
    [DataRow("put", "-q", "end{while(true){print 1}}")]
    [DataRow("sort", "-nr", "a")]
    [DataRow("stats1", "-a", "p50", "-f", "a")]
    [DataRow("seqgen", "--start", "1", "--stop", "1000000000000000")]
    public void Run_CancelledAtTheEndOfTheStream_Stops(params string[] arguments)
    {
        using CancellationTokenSource cancelling = new();
        FakeMillerSystem system = new();
        system.PortedVerbs["nothing"] = new CancellingVerb(cancelling);

        using StringWriter output = new();
        AssertCancelled(system, ["--icsv", "cat", "then", "nothing", "then", .. arguments, "in.csv"], TextReader.Null, output, cancelling);

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    [Timeout(Limit)]
    public async Task Run_StandardInputGivesNothing_Stops()
    {
        using AnonymousPipeServerStream server = new(PipeDirection.Out);
        using AnonymousPipeClientStream client = new(PipeDirection.In, server.ClientSafePipeHandle);
        using CancellationTokenSource cancelling = new();
        using NotingStream input = new(client);
        using StreamReader reader = new(input);
        Task run = Task.Run(() => Run(new FakeMillerSystem(), ["cat"], reader, TextWriter.Null, cancelling.Token), CancellationToken.None);
        await input.IsRead.Task.WaitAsync(this.TestContext.CancellationToken);

        await cancelling.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(this.TestContext.CancellationToken));

        // The read that was left behind ends now. On Linux the client cannot be closed before.
        await server.DisposeAsync();
    }

    [TestMethod]
    public void Run_CancelledBefore_DoesNothing()
    {
        using CancellationTokenSource cancelling = new();
        cancelling.Cancel();
        FakeMillerSystem system = new();
        using StringWriter output = new();

        AssertCancelled(system, ["--icsv", "tee", "out.csv", "in.csv"], TextReader.Null, output, cancelling);

        Assert.AreEqual(string.Empty, output.ToString());
        Assert.AreEqual(1, system.EndedRuns);
    }

    /// <summary>A command that was stopped looks like one that failed, and so does the run then.</summary>
    [TestMethod]
    public void Run_FailsOnceItIsCancelled_IsCancelled()
    {
        using CancellationTokenSource cancelling = new();
        FakeMillerSystem system = new();
        system.PortedVerbs["nothing"] = new CancellingVerb(cancelling, new NotSupportedException("stopped"));

        OperationCanceledException exception = Assert.ThrowsExactly<OperationCanceledException>(
            () => Run(system, ["--icsv", "nothing", "in.csv"], TextReader.Null, TextWriter.Null, cancelling.Token));

        Assert.AreEqual(cancelling.Token, exception.CancellationToken);
        Assert.IsInstanceOfType<NotSupportedException>(exception.InnerException);
    }

    [TestMethod]
    public void Run_CanBeCancelledButIsNot_GivesItsResult()
    {
        using CancellationTokenSource cancelling = new();
        using StringWriter output = new();

        Assert.AreEqual(0, Run(new FakeMillerSystem(), ["--icsv", "--ojson", "cat"], new StringReader("a\n1\n"), output, cancelling.Token));

        Assert.AreEqual("[\n{\n  \"a\": 1\n}\n]\n", output.ToString());
    }

    /// <summary>Whether standard output is a terminal decides what is written to it, so the run asks about the caller's writer and not the one that watches it.</summary>
    [TestMethod]
    public void Run_CanBeCancelled_AsksAboutTheCallersOutput()
    {
        using CancellationTokenSource cancelling = new();
        using StreamWriter given = new(new MemoryStream());
        List<TextWriter> asked = [];
        MillerSystem system = new FakeMillerSystem().System with
        {
            IsTerminal = output => Note(asked, output),
            IsProcessOutput = output => Note(asked, output),
        };

        new MillerCommand(system).Run(new SnipInvocation(["-n", "cat"], TextReader.Null, given, TextWriter.Null, cancelling.Token));

        Assert.IsTrue(asked.Count > 1 && asked.All(output => ReferenceEquals(output, given)));
    }

    [TestMethod]
    [Timeout(Limit)]
    [DataRow(false, DisplayName = "at the first record")]
    [DataRow(true, DisplayName = "at the end of the stream, when the run would have succeeded")]
    public void Run_InPlaceCancelled_LeavesTheFileItWorksOnAndThoseAfterIt(bool atTheEnd)
    {
        string first = this.Write("first.csv", "a\n1\n");
        string second = this.Write("second.csv", "a\n2\n");
        string third = this.Write("third.csv", "a\n3\n");
        using CancellationTokenSource cancelling = new();
        FakeMillerSystem fake = new();
        fake.PortedVerbs["nothing"] = new CancellingVerb(cancelling) { Run = 3, AtRecord = !atTheEnd };
        MillerCommand command = new(calls => fake.System with { Files = new MillerDiskFiles(OperatingSystem.IsWindows(), calls: calls) }, fake.PortedVerbs);

        Assert.ThrowsExactly<OperationCanceledException>(() => command.Run(
            new SnipInvocation(["-I", "--csv", "nothing", first, second, third], TextReader.Null, TextWriter.Null, TextWriter.Null, cancelling.Token)));

        Assert.AreEqual((string.Empty, "a\n2\n", "a\n3\n"), (File.ReadAllText(first), File.ReadAllText(second), File.ReadAllText(third)));
        Assert.HasCount(3, Directory.GetFiles(this.directory));
    }

    /// <summary>On Windows a file that is still open cannot be deleted, so there this fails if the run left one open.</summary>
    [TestMethod]
    public void Run_Cancelled_ClosesTheFilesItReadsAndWrites()
    {
        string input = this.Write("in.csv", "a\n1\n");
        string left = this.Write("left.csv", "a\n1\n2\n");
        string written = Path.Join(this.directory, "out.csv");
        using CancellationTokenSource cancelling = new();
        FakeMillerSystem fake = new();
        fake.PortedVerbs["nothing"] = new CancellingVerb(cancelling) { AtRecord = true };
        MillerCommand command = new(calls => fake.System with { Files = new MillerDiskFiles(OperatingSystem.IsWindows(), calls: calls) }, fake.PortedVerbs);
        string[] arguments = ["--csv", "tee", written, "then", "join", "-s", "-j", "a", "-f", left, "then", "nothing", input];

        Assert.ThrowsExactly<OperationCanceledException>(() => command.Run(
            new SnipInvocation(arguments, TextReader.Null, TextWriter.Null, TextWriter.Null, cancelling.Token)));

        foreach (string path in Directory.GetFiles(this.directory))
        {
            using FileStream alone = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        Assert.IsTrue(File.Exists(written));
    }

    private static bool Note(List<TextWriter> asked, TextWriter output)
    {
        asked.Add(output);
        return false;
    }

    private static int Run(FakeMillerSystem system, string[] arguments, TextReader input, TextWriter output, CancellationToken cancellation) =>
        new MillerCommand(system.System, system.PortedVerbs).Run(new SnipInvocation(arguments, input, output, TextWriter.Null, cancellation));

    private static void AssertCancelled(FakeMillerSystem system, string[] arguments, TextReader input, TextWriter output, CancellationTokenSource cancelling) =>
        Assert.ThrowsExactly<OperationCanceledException>(() => Run(system, arguments, input, output, cancelling.Token));

    private string Write(string name, string text)
    {
        string path = Path.Join(this.directory, name);
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>The same text again and again, which cancels the run once it has given some of it.</summary>
    private sealed class EndlessText(string text, CancellationTokenSource cancelling) : TextReader
    {
        private long position;

        public override int Peek() => text[(int)(this.position % text.Length)];

        public override int Read()
        {
            if (this.position == 20_000)
            {
                cancelling.Cancel();
            }

            int next = this.Peek();
            this.position++;
            return next;
        }
    }

    /// <summary>Standard output that cancels the run at the first write.</summary>
    private sealed class CancellingWriter(CancellationTokenSource cancelling) : StringWriter
    {
        public int Writes { get; private set; }

        public override void Write(string? value)
        {
            this.Writes++;
            cancelling.Cancel();
        }
    }

    /// <summary>Says when it is read.</summary>
    private sealed class NotingStream(Stream stream) : Stream
    {
        public TaskCompletionSource IsRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            this.IsRead.TrySetResult();
            return stream.Read(buffer, offset, count);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>Drops every record but, unlike <c>nothing</c>, cancels the run it is in, and may fail then.</summary>
    private sealed class CancellingVerb(CancellationTokenSource cancelling, Exception? failure = null) : IMillerVerb
    {
        private int runs;

        public string Name => "nothing";

        public string Usage => string.Empty;

        /// <summary>Gets which of the runs that build this verb is cancelled, from 1; <c>-I</c> builds it once more than there are files.</summary>
        public int Run { get; init; } = 1;

        /// <summary>Gets a value indicating whether a record cancels the run rather than the end of the stream.</summary>
        public bool AtRecord { get; init; }

        public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, IMillerFiles files) => MillerVerbAnswer.Ran(verbIndex + 1, null);

        public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams) =>
            MillerVerbAnswer.Ran(1, new Transformer(this, ++this.runs == this.Run));

        private void Cancel()
        {
            cancelling.Cancel();
            if (failure is not null)
            {
                throw failure;
            }
        }

        private sealed class Transformer(CancellingVerb verb, bool cancels) : IRecordTransformer
        {
            public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
            {
                if (cancels && verb.AtRecord)
                {
                    verb.Cancel();
                    sink.Emit(record);
                }
            }

            public void EndOfStream(RecordContext context, IRecordSink sink)
            {
                if (cancels && !verb.AtRecord)
                {
                    verb.Cancel();
                }
            }
        }
    }
}
