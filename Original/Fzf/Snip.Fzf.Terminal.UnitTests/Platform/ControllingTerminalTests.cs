using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.Fzf.Terminal.UnitTests.Input;
using Snip.TerminalDevices;

namespace Snip.Fzf.Terminal.UnitTests.Platform;

[TestClass]
public sealed class ControllingTerminalTests
{
    private readonly ManualClock clock = new();
    private readonly FakeTerminalDevice device;
    private Action beforeExit = () => { };
    private Func<bool> ignoresInterrupt = () => false;

    public ControllingTerminalTests() => device = new FakeTerminalDevice(clock);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Open_ReturnsTheTerminalInRawMode()
    {
        using ControllingTerminal terminal = OpenTerminal();

        Assert.AreSequenceEqual(["raw"], device.Calls);
        Assert.AreEqual(new TerminalSize(80, 24), terminal.Size);
        Assert.AreEqual(TerminalColourDepth.Extended256, terminal.ColourDepth);
    }

    [TestMethod]
    public void Open_NoTerminal_IsUnavailableWithTheReason()
    {
        FzfTerminalOpening opening = Open(() => throw new IOException("no such device"));

        Assert.AreEqual(new FzfTerminalUnavailable("no such device"), opening);
    }

    [TestMethod]
    public void Open_AccessDenied_IsUnavailable()
    {
        FzfTerminalOpening opening = Open(() => throw new UnauthorizedAccessException("denied"));

        Assert.AreEqual(new FzfTerminalUnavailable("denied"), opening);
    }

    [TestMethod]
    public void Open_AnotherFailure_IsNotHidden() =>
        Assert.ThrowsExactly<InvalidOperationException>(() => Open(() => throw new InvalidOperationException()));

    [TestMethod]
    public void Open_RawModeRefused_RestoresClosesAndIsUnavailable()
    {
        device.RawModeRefusal = "refused";

        FzfTerminalOpening opening = Open(() => device);

        Assert.AreEqual(new FzfTerminalUnavailable("refused"), opening);
        Assert.AreSequenceEqual(["raw", "restore", "stop size watch", "stop exit watch", "close"], device.Calls);
    }

    [TestMethod]
    public void Open_SizeUnknown_TakesTheEnvironments()
    {
        device.SizeNow = null;

        using ControllingTerminal terminal = OpenTerminal();

        Assert.AreEqual(new TerminalSize(132, 24), terminal.Size);
    }

    [TestMethod]
    public void Dispose_Twice_RestoresOnce()
    {
        ControllingTerminal terminal = OpenTerminal();

        terminal.Dispose();
        terminal.Dispose();

        Assert.AreSequenceEqual(["raw", "restore", "stop size watch", "stop exit watch", "close"], device.Calls);
    }

    [TestMethod]
    public void Dispose_AfterTheExitWatchRestored_DoesNotRestoreAgain()
    {
        ControllingTerminal terminal = OpenTerminal();

        beforeExit();
        terminal.Dispose();
        beforeExit();

        Assert.HasCount(1, device.Calls.Where(call => call == "restore"));
    }

    [TestMethod]
    public void EnterRawMode_ScopeDisposed_RestoresOnceUntilEnteredAgain()
    {
        using ControllingTerminal terminal = OpenTerminal();

        IDisposable first = terminal.EnterRawMode();
        first.Dispose();
        terminal.EnterRawMode();
        first.Dispose();

        Assert.AreSequenceEqual(["raw", "restore", "raw"], device.Calls);
    }

    [TestMethod]
    public void EnterRawMode_AfterDispose_Throws()
    {
        ControllingTerminal terminal = OpenTerminal();
        terminal.Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(terminal.EnterRawMode);
    }

    [TestMethod]
    public void Interrupt_IsIgnoredOnlyWhileRawModeIsLeftForACommand()
    {
        ControllingTerminal terminal = OpenTerminal();
        bool whileRaw = ignoresInterrupt();

        terminal.EnterRawMode().Dispose();
        bool whileSuspended = ignoresInterrupt();
        terminal.Dispose();
        bool afterClosing = ignoresInterrupt();

        Assert.IsFalse(whileRaw);
        Assert.IsTrue(whileSuspended);
        Assert.IsFalse(afterClosing);
    }

    [TestMethod]
    public async Task ReadEventAsync_ReturnsEveryKeyOfOneRead()
    {
        using ControllingTerminal terminal = OpenTerminal();
        device.Input.Enqueue("a\e[A"u8.ToArray());

        FzfTerminalEvent first = await ReadAsync(terminal);
        FzfTerminalEvent second = await ReadAsync(terminal);

        Assert.AreEqual(new Rune('a'), ((FzfKeyEvent)first).Character);
        Assert.AreEqual(FzfKey.Up, ((FzfKeyEvent)second).Key);
        Assert.AreSequenceEqual([ControllingTerminal.LongestRead], device.ReadTimeouts);
    }

    [TestMethod]
    public async Task ReadEventAsync_KeyThenEscape_WaitsOutEscDelayBeforeReturningTheKey()
    {
        using ControllingTerminal terminal = OpenTerminal();
        device.Input.Enqueue("a\e"u8.ToArray());

        FzfTerminalEvent first = await ReadAsync(terminal);
        FzfTerminalEvent second = await ReadAsync(terminal);

        Assert.AreEqual(new Rune('a'), ((FzfKeyEvent)first).Character);
        Assert.AreEqual(FzfKey.Escape, ((FzfKeyEvent)second).Key);

        // ESCDELAY is 70 here: one whole wait, then the 20 milliseconds left.
        Assert.AreSequenceEqual(
            [ControllingTerminal.LongestRead, ControllingTerminal.LongestRead, TimeSpan.FromMilliseconds(20)],
            device.ReadTimeouts);
    }

    [TestMethod]
    public async Task ReadEventAsync_CancelledWhileAKeyArrives_KeepsTheKeyForTheNextRead()
    {
        using ControllingTerminal terminal = OpenTerminal();
        using CancellationTokenSource cancellation = new();
        device.Input.Enqueue("a"u8.ToArray());
        device.OnRead = cancellation.Cancel;

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () => await terminal.ReadEventAsync(cancellation.Token));
        FzfTerminalEvent next = await ReadAsync(terminal);

        Assert.AreEqual(new Rune('a'), ((FzfKeyEvent)next).Character);
    }

    [TestMethod]
    public async Task ReadEventAsync_DisposedWhileWaiting_Throws()
    {
        ControllingTerminal terminal = OpenTerminal();
        device.OnRead = terminal.Dispose;

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(async () => await ReadAsync(terminal));
    }

    [TestMethod]
    public async Task ReadEventAsync_TerminalGone_Throws()
    {
        using ControllingTerminal terminal = OpenTerminal();
        device.OnRead = () => throw new EndOfStreamException();

        await Assert.ThrowsExactlyAsync<EndOfStreamException>(async () => await ReadAsync(terminal));
    }

    [TestMethod]
    public async Task SizeSignal_NewSize_RaisesOneResizeEventHoweverOftenSignalled()
    {
        using ControllingTerminal terminal = OpenTerminal();
        device.RaiseSizeSignal();
        device.SizeNow = new TerminalDeviceSize(100, 30);

        device.RaiseSizeSignal();
        device.RaiseSizeSignal();
        device.Input.Enqueue("a"u8.ToArray());
        FzfTerminalEvent first = await ReadAsync(terminal);
        FzfTerminalEvent second = await ReadAsync(terminal);

        Assert.AreEqual(new FzfResizeEvent(new TerminalSize(100, 30)), first);
        Assert.AreEqual(new TerminalSize(100, 30), terminal.Size);
        Assert.IsInstanceOfType<FzfKeyEvent>(second);
    }

    [TestMethod]
    public async Task SizeSignal_NewPixelHeightAlone_RaisesAResizeEventWithIt()
    {
        device.SizeNow = new TerminalDeviceSize(80, 24) { PixelHeight = 480 };
        using ControllingTerminal terminal = OpenTerminal();
        Assert.AreEqual(480, terminal.Size.PixelHeight);
        device.SizeNow = new TerminalDeviceSize(80, 24) { PixelHeight = 960 };

        device.RaiseSizeSignal();
        FzfTerminalEvent first = await ReadAsync(terminal);

        Assert.AreEqual(new FzfResizeEvent(new TerminalSize(80, 24) { PixelHeight = 960 }), first);
    }

    [TestMethod]
    public void SizeSignal_SizeUnknownOrTerminalClosed_KeepsTheSize()
    {
        ControllingTerminal terminal = OpenTerminal();

        device.SizeNow = null;
        device.RaiseSizeSignal();
        terminal.Dispose();
        device.SizeNow = new TerminalDeviceSize(100, 30);
        device.RaiseSizeSignal();

        Assert.AreEqual(new TerminalSize(80, 24), terminal.Size);
    }

    [TestMethod]
    public async Task WriteAsync_WritesTheBytesAsTheyAre()
    {
        using ControllingTerminal terminal = OpenTerminal();

        await terminal.WriteAsync("\e[Jé"u8.ToArray(), TestContext.CancellationToken);

        Assert.AreSequenceEqual("\e[Jé"u8.ToArray(), device.Written);
    }

    [TestMethod]
    public async Task WriteAsync_CancelledOrDisposed_ThrowsAndWritesNothing()
    {
        ControllingTerminal terminal = OpenTerminal();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () => await terminal.WriteAsync("a"u8.ToArray(), new CancellationToken(canceled: true)));
        terminal.Dispose();
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(async () => await terminal.WriteAsync("a"u8.ToArray(), TestContext.CancellationToken));

        Assert.IsEmpty(device.Written);
    }

    private ValueTask<FzfTerminalEvent> ReadAsync(ControllingTerminal terminal) => terminal.ReadEventAsync(TestContext.CancellationToken);

    private ControllingTerminal OpenTerminal() => (ControllingTerminal)((FzfTerminalOpened)Open(() => device)).Terminal;

    private FzfTerminalOpening Open(Func<ITerminalDevice> openDevice) => ControllingTerminal.Open(
        openDevice,
        WatchExit,
        () => TerminalColourDepth.Extended256,
        name => name switch { "ESCDELAY" => "70", "COLUMNS" => "132", _ => null },
        clock);

    private IDisposable WatchExit(Action onExit, Func<bool> onInterrupt)
    {
        beforeExit = onExit;
        ignoresInterrupt = onInterrupt;
        return new FakeTerminalDevice.Watch(() => device.Calls.Add("stop exit watch"));
    }
}
