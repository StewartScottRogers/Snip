using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Model;

[TestClass]
public sealed class ScriptedTerminalTests
{
    private static readonly TerminalSize EightyByTwentyFour = new(80, 24);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Constructor_SizeAndDepth_AreReported()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour, TerminalColourDepth.Extended256);

        Assert.AreEqual(EightyByTwentyFour, terminal.Size);
        Assert.AreEqual(TerminalColourDepth.Extended256, terminal.ColourDepth);
        Assert.AreEqual(TerminalColourDepth.TrueColour, new ScriptedTerminal(EightyByTwentyFour).ColourDepth);
    }

    [TestMethod]
    public async Task ReadEventAsync_QueuedEvents_ReturnsThemInOrder()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);
        FzfKeyEvent enter = new(FzfKey.Enter, FzfKeyModifiers.None, null, [0x0d]);
        FzfPasteEvent paste = new("pasted");
        terminal.Enqueue(enter, paste);
        terminal.Enqueue(new FzfCursorPositionEvent(0, 0));

        FzfTerminalEvent first = await terminal.ReadEventAsync(TestContext.CancellationToken);
        FzfTerminalEvent second = await terminal.ReadEventAsync(TestContext.CancellationToken);
        FzfTerminalEvent third = await terminal.ReadEventAsync(TestContext.CancellationToken);

        Assert.AreEqual<FzfTerminalEvent>(enter, first);
        Assert.AreEqual<FzfTerminalEvent>(paste, second);
        Assert.AreEqual<FzfTerminalEvent>(new FzfCursorPositionEvent(0, 0), third);
    }

    [TestMethod]
    public async Task ReadEventAsync_PendingReadCancelled_ThrowsOperationCanceled()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);
        using CancellationTokenSource cancellation = new();
        ValueTask<FzfTerminalEvent> pending = terminal.ReadEventAsync(cancellation.Token);
        Assert.IsFalse(pending.IsCompleted);

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await pending);
    }

    [TestMethod]
    public async Task ReadEventAsync_EventQueuedWhileWaiting_ReturnsIt()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);
        ValueTask<FzfTerminalEvent> pending = terminal.ReadEventAsync(TestContext.CancellationToken);

        terminal.Enqueue(new FzfPasteEvent("late"));

        Assert.AreEqual<FzfTerminalEvent>(new FzfPasteEvent("late"), await pending);
    }

    [TestMethod]
    public async Task WriteAsync_Bytes_RecordsEachWriteWithTheSize()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);
        byte[] buffer = Encoding.ASCII.GetBytes("\u001b[?1049h");

        await terminal.WriteAsync(buffer, TestContext.CancellationToken);
        buffer[0] = (byte)'X';
        terminal.RaiseResize(new TerminalSize(40, 10));
        await terminal.WriteAsync("ab"u8.ToArray(), TestContext.CancellationToken);

        Assert.HasCount(2, terminal.Writes);
        Assert.AreEqual("\u001b[?1049h", Encoding.ASCII.GetString(terminal.Writes[0].Bytes));
        Assert.AreEqual(EightyByTwentyFour, terminal.Writes[0].Size);
        Assert.AreEqual(new TerminalSize(40, 10), terminal.Writes[1].Size);
        Assert.AreEqual("\u001b[?1049hab", Encoding.ASCII.GetString(terminal.WrittenBytes()));
    }

    [TestMethod]
    public async Task WriteAsync_Cancelled_ThrowsAndRecordsNothing()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await terminal.WriteAsync("a"u8.ToArray(), new CancellationToken(canceled: true)));

        Assert.IsEmpty(terminal.Writes);
    }

    [TestMethod]
    public async Task RaiseResize_NewSize_ChangesSizeAndQueuesAResizeEvent()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);

        terminal.RaiseResize(new TerminalSize(100, 30));

        Assert.AreEqual(new TerminalSize(100, 30), terminal.Size);
        Assert.AreEqual<FzfTerminalEvent>(new FzfResizeEvent(new TerminalSize(100, 30)), await terminal.ReadEventAsync(TestContext.CancellationToken));
    }

    [TestMethod]
    public void EnterRawMode_Scope_IsRawUntilDisposed()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);

        IDisposable scope = terminal.EnterRawMode();
        bool rawInside = terminal.IsRawMode;
        scope.Dispose();

        Assert.IsTrue(rawInside);
        Assert.IsFalse(terminal.IsRawMode);
    }

    [TestMethod]
    public void EnterRawMode_AlreadyRaw_Throws()
    {
        ScriptedTerminal terminal = new(EightyByTwentyFour);
        using IDisposable scope = terminal.EnterRawMode();

        Assert.ThrowsExactly<InvalidOperationException>(() => terminal.EnterRawMode());
    }
}
