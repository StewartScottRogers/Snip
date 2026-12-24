using System.Text;

namespace Snip.Cancellation;

[TestClass]
public sealed class CancellableCallsTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    public void Call_NothingCanCancel_IsMadeOnTheCallersThread()
    {
        using CancellableCalls calls = new(CancellationToken.None);

        Assert.AreEqual(Environment.CurrentManagedThreadId, calls.Call(() => Environment.CurrentManagedThreadId));
    }

    [TestMethod]
    public void Call_Twice_IsMadeOnOneOtherThread()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);

        int first = calls.Call(() => Environment.CurrentManagedThreadId);

        Assert.AreNotEqual(Environment.CurrentManagedThreadId, first);
        Assert.AreEqual(first, calls.Call(() => Environment.CurrentManagedThreadId));
    }

    [TestMethod]
    public void Call_Throws_ThrowsTheSameToTheCaller()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        FileNotFoundException failure = new("gone");

        Assert.AreSame(failure, Assert.ThrowsExactly<FileNotFoundException>(() => calls.Call<int>(() => throw failure)));
    }

    [TestMethod]
    public void Call_CancelledBefore_IsNotMade()
    {
        using CancellableCalls calls = new(new CancellationToken(true));
        bool isMade = false;

        Assert.ThrowsExactly<OperationCanceledException>(() => calls.Call(() => isMade = true));

        Assert.IsFalse(isMade);
    }

    [TestMethod]
    public async Task Call_CancelledWhileItWaits_EndsAndClosesWhatTheCallGivesLater()
    {
        using ManualResetEventSlim letGo = new();
        TaskCompletionSource reached = new();
        WaitingStream late = new();

        await CancelledRun.AssertStopsAsync(
            calls => calls.Call(() =>
            {
                reached.SetResult();
                letGo.Wait();
                return late;
            }),
            reached.Task);

        Assert.IsFalse(late.Closed.Task.IsCompleted);
        letGo.Set();
        await late.Closed.Task.WaitAsync(CancelledRun.Limit, this.TestContext.CancellationToken);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Call_LeftBehind_MayFailOrGiveANumber(bool fails)
    {
        using ManualResetEventSlim letGo = new();
        TaskCompletionSource reached = new();
        TaskCompletionSource ended = new();

        await CancelledRun.AssertStopsAsync(
            calls => calls.Call(() =>
            {
                reached.SetResult();
                letGo.Wait();
                ended.SetResult();
                return fails ? throw new IOException("late") : 1;
            }),
            reached.Task);

        letGo.Set();
        await ended.Task.WaitAsync(CancelledRun.Limit, this.TestContext.CancellationToken);
    }

    [TestMethod]
    public void NothingCanCancel_GivesBackWhatItWasGiven()
    {
        using CancellableCalls calls = new(CancellationToken.None);
        using MemoryStream stream = new();
        using StringReader input = new("a");
        using StreamWriter output = new(stream);

        Assert.AreSame(stream, calls.Own(stream));
        Assert.AreSame(input, calls.Watch(input));
        Assert.AreSame(output, calls.Watch(output));
    }

    [TestMethod]
    public void Dispose_ClosesOnlyTheStreamsStillOpen()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        MemoryStream left = new();
        MemoryStream closed = new();
        calls.Own(left);
        calls.Own(closed).Dispose();
        Assert.IsTrue(left.CanRead);
        Assert.IsFalse(closed.CanRead);

        calls.Dispose();

        Assert.IsFalse(left.CanRead);
    }

    [TestMethod]
    public void WatchInput_StreamReader_ReadsTheSameTextAndLeavesTheStreamOpen()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using MemoryStream bytes = new(Encoding.Latin1.GetBytes("é1"));
        using StreamReader input = new(bytes, Encoding.Latin1);

        using (TextReader watched = calls.Watch(input))
        {
            Assert.AreEqual("é1", watched.ReadToEnd());
        }

        Assert.IsTrue(bytes.CanRead);
    }

    [TestMethod]
    public void WatchOutput_TextTheCallerHolds_IsWrittenDirectly()
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        using StringWriter output = new();

        Assert.AreSame(output, calls.Watch(output));
    }
}
