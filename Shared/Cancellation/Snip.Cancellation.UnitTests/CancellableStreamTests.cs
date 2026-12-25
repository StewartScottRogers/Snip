using System.IO.Pipes;

namespace Snip.Cancellation;

[TestClass]
public sealed class CancellableStreamTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public void File_ReadsWritesAndSeeksAsTheStreamDoes()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using MemoryStream inner = new();
        using Stream stream = calls.Own(inner);

        stream.Write([1, 2, 3, 4], 1, 3);
        stream.Flush();
        stream.SetLength(2);
        Assert.AreEqual(0, stream.Seek(0, SeekOrigin.Begin));
        stream.Position = 1;
        byte[] read = new byte[4];

        Assert.AreEqual(1, stream.Read(read, 2, 2));
        Assert.AreSequenceEqual(new byte[] { 0, 0, 3, 0 }, read);
        Assert.AreEqual((2L, 2L), (stream.Length, stream.Position));
        Assert.IsTrue(stream.CanRead && stream.CanWrite && stream.CanSeek);
    }

    [TestMethod]
    public void File_Cancelled_IsReadAndWrittenNoFurther()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using MemoryStream inner = new([1, 2]);
        using Stream stream = calls.Own(inner);
        source.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => stream.ReadByte());
        Assert.ThrowsExactly<OperationCanceledException>(() => stream.WriteByte(1));
        Assert.AreEqual(0, inner.Position);
    }

    [TestMethod]
    public async Task Pipe_MoreThanOneCallTakes_ArrivesWhole()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls writing = new(source.Token);
        using CancellableCalls reading = new(source.Token);
        using AnonymousPipeServerStream server = new(PipeDirection.Out);
        using AnonymousPipeClientStream client = new(PipeDirection.In, server.ClientSafePipeHandle);
        byte[] sent = [.. Enumerable.Range(0, 200_000).Select(number => (byte)(number % 251))];
        Task write = Task.Run(
            () =>
            {
                using Stream to = writing.Own(server);
                to.Write(sent);
                to.Flush();
            },
            this.TestContext.CancellationToken);
        using MemoryStream received = new();

        await Task.Run(() => reading.Own(client).CopyTo(received), this.TestContext.CancellationToken).WaitAsync(CancelledRun.Limit, this.TestContext.CancellationToken);
        await write;

        Assert.AreSequenceEqual(sent, received.ToArray());
    }

    [TestMethod]
    public async Task Read_NothingComes_StopsWhenCancelledAndTheStreamIsClosed()
    {
        WaitingStream pipe = new();
        await CancelledRun.AssertStopsAsync(calls => calls.Own(pipe).ReadExactly(new byte[1]), pipe.Waits.Task);

        await pipe.Closed.Task.WaitAsync(CancelledRun.Limit, this.TestContext.CancellationToken);
        pipe.LetGo();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Write_NobodyReads_StopsWhenCancelledAndClosingDoesNotWaitEither(bool closingFails)
    {
        WaitingStream pipe = new(canWrite: true) { FailureOnClose = closingFails ? new IOException("gone") : null };
        await CancelledRun.AssertStopsAsync(calls => calls.Own(pipe).WriteByte(1), pipe.Waits.Task);

        Assert.IsFalse(pipe.Closed.Task.IsCompleted);
        pipe.LetGo();
        await pipe.Closed.Task.WaitAsync(CancelledRun.Limit, this.TestContext.CancellationToken);
    }

    [TestMethod]
    public async Task Flush_NobodyReads_StopsWhenCancelled()
    {
        WaitingStream pipe = new(canWrite: true);
        await CancelledRun.AssertStopsAsync(calls => calls.Own(pipe).Flush(), pipe.Waits.Task);
        pipe.LetGo();
    }
}
