namespace Snip.Fzf.Process.Running;

/// <summary>
/// What <see cref="SystemProcessRunner"/> makes of a cancellation, for each order of events, with a child that is no process.
/// </summary>
[TestClass]
public sealed class SystemProcessRunnerCancellationTests
{
    public required TestContext TestContext { get; init; }

    /// <summary>The order that a busy computer gave on Windows: the kill ends the output before the cancellation reaches the reads.</summary>
    [TestMethod]
    [DataRow(FzfOutputMode.Capture, FzfOutputMode.Capture)]
    [DataRow(FzfOutputMode.Capture, FzfOutputMode.MergeIntoStandardOutput)]
    [DataRow(FzfOutputMode.Discard, FzfOutputMode.Discard)]
    [DataRow(FzfOutputMode.Stream, FzfOutputMode.Discard)]
    [DataRow(FzfOutputMode.Inherit, FzfOutputMode.Inherit)]
    [DataRow(FzfOutputMode.InheritOrTerminal, FzfOutputMode.InheritOrTerminal)]
    public async Task CollectOrKillAsync_KilledBeforeItsReadsAreCancelled_Throws(FzfOutputMode output, FzfOutputMode error)
    {
        using CancellationTokenSource cancellation = new();
        ChildThatIgnoresTokens child = new();

        Task<FzfProcessResult> running = SystemProcessRunner.CollectOrKillAsync(child, RequestFor(output, error), cancellation.Token);
        Assert.IsFalse(running.IsCompleted);
        await cancellation.CancelAsync();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => running);
        Assert.IsTrue(child.IsKilled);
        Assert.IsTrue(child.IsDisposed);
    }

    [TestMethod]
    [DataRow(FzfOutputMode.Capture)]
    [DataRow(FzfOutputMode.Discard)]
    [DataRow(FzfOutputMode.Stream)]
    [DataRow(FzfOutputMode.Inherit)]
    public async Task CollectOrKillAsync_CancelledAfterTheChildEndedByItself_Throws(FzfOutputMode output)
    {
        using CancellationTokenSource cancellation = new();
        ChildThatIgnoresTokens child = new() { WhenExitIsSeen = cancellation.Cancel };
        child.End(0);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => SystemProcessRunner.CollectOrKillAsync(child, RequestFor(output, FzfOutputMode.Discard), cancellation.Token));

        Assert.IsTrue(child.IsDisposed);
    }

    [TestMethod]
    public async Task CollectOrKillAsync_ReaderFailsOnceCancelled_KillsTheChildAndThrowsTheCancellation()
    {
        using CancellationTokenSource cancellation = new();
        ChildThatIgnoresTokens child = new();
        FzfProcessRequest request = RequestFor(FzfOutputMode.Stream, FzfOutputMode.Discard) with
        {
            StandardOutputReader = async (_, _) =>
            {
                await cancellation.CancelAsync();
                throw new InvalidOperationException("The reader failed.");
            },
        };

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => SystemProcessRunner.CollectOrKillAsync(child, request, cancellation.Token));

        Assert.IsTrue(child.IsKilled);
    }

    [TestMethod]
    public async Task CollectOrKillAsync_NotCancelled_ReturnsTheExitCodeAndKillsNothing()
    {
        ChildThatIgnoresTokens child = new();
        child.End(3);

        FzfProcessResult result = await SystemProcessRunner.CollectOrKillAsync(child, RequestFor(FzfOutputMode.Stream, FzfOutputMode.Discard), TestContext.CancellationToken);

        Assert.AreEqual(3, result.ExitCode);
        Assert.IsFalse(child.IsKilled);
        Assert.IsTrue(child.IsDisposed);
    }

    private static FzfProcessRequest RequestFor(FzfOutputMode output, FzfOutputMode error) => new(FzfCommandLine.Of("x"))
    {
        StandardOutput = output,
        StandardError = error,
        StandardOutputReader = output == FzfOutputMode.Stream ? (stream, _) => stream.CopyToAsync(Stream.Null, CancellationToken.None) : null,
    };

    /// <summary>A child whose reads and wait end only when it does, never because their token is cancelled.</summary>
    private sealed class ChildThatIgnoresTokens : FzfStartedChild
    {
        private readonly TaskCompletionSource<int> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ChildThatIgnoresTokens()
        {
            StandardOutput = new StreamThatEndsWith(ended.Task);
            StandardError = new StreamThatEndsWith(ended.Task);
        }

        public bool IsKilled { get; private set; }

        public bool IsDisposed { get; private set; }

        /// <summary>Runs when the wait for the exit ends, before the runner sees the exit code.</summary>
        public Action WhenExitIsSeen { get; init; } = () => { };

        public override Stream? StandardInput => null;

        public override Stream StandardOutput { get; }

        public override Stream StandardError { get; }

        public void End(int exitCode) => ended.TrySetResult(exitCode);

        public override void Kill()
        {
            IsKilled = true;
            End(-1);
        }

        public override async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
        {
            int exitCode = await ended.Task;
            WhenExitIsSeen();
            return exitCode;
        }

        public override void Dispose() => IsDisposed = true;
    }

    /// <summary>Output without a byte in it that ends when a task does.</summary>
    private sealed class StreamThatEndsWith(Task ended) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await ended;
            return 0;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush() => throw new NotSupportedException();
    }
}
