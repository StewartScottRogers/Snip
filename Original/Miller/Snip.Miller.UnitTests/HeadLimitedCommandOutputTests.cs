namespace Snip.Miller;

/// <summary>How long a command's output is read once every further record is ignored, on a clock that goes on only when a test says so (ADR-0451).</summary>
[TestClass]
public sealed class HeadLimitedCommandOutputTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public void Read_RecordsAreWanted_HasNoTimeLimit()
    {
        ManualTimerClock clock = new();
        using HeadLimitedCommandOutput output = new(new MemoryStream([1, 2, 3]), () => false, clock);

        Assert.AreEqual(2, output.Read(new byte[2], 0, 2));
        Assert.AreEqual(1, output.Read(new byte[2], 0, 2));
        Assert.AreEqual(0, output.Read(new byte[2], 0, 2));
        Assert.IsNull(clock.DueTime);
    }

    /// <summary>The verbs are done before the command starts, as for the input after the one that was stopped: it may start slowly.</summary>
    [TestMethod]
    public void Read_RecordsAreIgnoredFromTheStart_TheTimeStartsOnceTheCommandHasWritten()
    {
        ManualTimerClock clock = new();
        using HeadLimitedCommandOutput output = new(new MemoryStream([1, 2]), () => true, clock);

        Assert.AreEqual(1, output.Read(new byte[1], 0, 1));
        Assert.IsNull(clock.DueTime);
        Assert.AreEqual(1, output.Read(new byte[1], 0, 1));
        Assert.AreEqual(HeadLimitedCommandOutput.LongestReadOn, clock.DueTime);
    }

    [TestMethod]
    public void Read_WithinTheTime_GivesEveryByteToTheEnd()
    {
        byte[] bytes = [.. Enumerable.Range(0, 10).Select(number => (byte)number)];
        using HeadLimitedCommandOutput output = new(new MemoryStream(bytes), () => true, new ManualTimerClock());
        List<byte> read = [];
        foreach (int size in new[] { 1, 2, 1, 4, 9, 9 })
        {
            byte[] buffer = new byte[size];
            read.AddRange(buffer[..output.Read(buffer)]);
        }

        Assert.AreSequenceEqual(bytes, read);
    }

    [TestMethod]
    public void Read_TheTimeIsUpBetweenReads_ReadsNoMore()
    {
        ManualTimerClock clock = new();
        MemoryStream command = new([1, 2, 3]);
        using HeadLimitedCommandOutput output = new(command, () => true, clock);
        output.ReadExactly(new byte[1]);
        output.ReadExactly(new byte[1]);

        clock.GoOff();

        Assert.ThrowsExactly<CommandOutputLeftException>(() => output.Read(new byte[1], 0, 1));
        Assert.AreEqual(2, command.Position);
    }

    [TestMethod]
    public async Task Read_CommandIsSilentWhenTheTimeIsUp_GivesTheReadUpAndClosesTheOutput()
    {
        ManualTimerClock clock = new();
        using SilentAfter command = new("a", () => { });
        HeadLimitedCommandOutput output = new(command, () => true, clock);
        output.ReadExactly(new byte[1]);

        Task<int> read = Task.Factory.StartNew(() => output.Read(new byte[1], 0, 1), this.TestContext.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await command.IsWaitedFor.WaitAsync(this.TestContext.CancellationToken);
        clock.GoOff();

        await Assert.ThrowsExactlyAsync<CommandOutputLeftException>(() => read);
        output.Dispose();
        Assert.IsTrue(command.IsDisposed);
        Assert.IsTrue(clock.TimerIsDisposed);
    }

    /// <summary>A cancelled run is not taken for a command that was left.</summary>
    [TestMethod]
    public void Read_TheRunIsCancelled_IsTheCancellation()
    {
        using CancellationTokenSource run = new();
        using HeadLimitedCommandOutput output = new(new CancelledOnSecondRead(run), () => true, new ManualTimerClock());
        output.ReadExactly(new byte[1]);

        OperationCanceledException exception = Assert.ThrowsExactly<OperationCanceledException>(() => output.Read(new byte[1], 0, 1));

        Assert.AreEqual(run.Token, exception.CancellationToken);
    }

    [TestMethod]
    public void Stream_CanOnlyBeRead()
    {
        using HeadLimitedCommandOutput output = new(new MemoryStream(), () => true, new ManualTimerClock());

        output.Flush();

        Assert.AreEqual((true, false, false), (output.CanRead, output.CanSeek, output.CanWrite));
        Assert.ThrowsExactly<NotSupportedException>(() => output.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => output.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => output.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => output.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => output.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => output.Write([1], 0, 1));
    }

    private sealed class CancelledOnSecondRead(CancellationTokenSource run) : MemoryStream([1])
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (this.Position == 1)
            {
                run.Cancel();
                run.Token.ThrowIfCancellationRequested();
            }

            return base.Read(buffer, offset, count);
        }
    }
}
