using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfOnDemandTerminalTests
{
    private readonly ClosableTerminal real = new();
    private int openings;

    [TestMethod]
    public void Size_BeforeRawMode_OpensTheTerminalAndGivesItBack()
    {
        using FzfOnDemandTerminal terminal = Create();

        Assert.AreEqual(new TerminalSize(40, 10), terminal.Size);
        Assert.AreEqual(1, openings);
        Assert.AreEqual(1, real.Closings);
        Assert.AreEqual(TerminalColourDepth.Basic16, terminal.ColourDepth);
    }

    [TestMethod]
    public async Task EnterRawMode_OpensTheTerminalOnceAndKeepsItUntilDisposed()
    {
        FzfOnDemandTerminal terminal = Create();

        terminal.EnterRawMode().Dispose();
        using (terminal.EnterRawMode())
        {
            Assert.IsTrue(real.Script.IsRawMode);
            real.Script.Enqueue(new FzfPasteEvent("x"));
            await terminal.WriteAsync("y"u8.ToArray(), CancellationToken.None);
            Assert.AreEqual(new FzfPasteEvent("x"), await terminal.ReadEventAsync(CancellationToken.None));
            Assert.AreEqual(new TerminalSize(40, 10), terminal.Size);
        }

        CollectionAssert.AreEqual("y"u8.ToArray(), real.Script.WrittenBytes());
        Assert.AreEqual(1, openings);
        Assert.AreEqual(0, real.Closings);
        terminal.Dispose();
        Assert.AreEqual(1, real.Closings);
    }

    [TestMethod]
    public void NoTerminal_HasADefaultSizeAndRefusesRawMode()
    {
        using FzfOnDemandTerminal terminal = new(() => new FzfTerminalUnavailable("none"), TerminalColourDepth.Basic16, "message");

        Assert.AreEqual(FzfOnDemandTerminal.SizeWithoutTerminal, terminal.Size);
        Assert.AreEqual("message", Assert.ThrowsExactly<IOException>(terminal.EnterRawMode).Message);
    }

    [TestMethod]
    public async Task ReadAndWrite_BeforeRawMode_Throw()
    {
        using FzfOnDemandTerminal terminal = Create();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await terminal.ReadEventAsync(CancellationToken.None));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await terminal.WriteAsync(default, CancellationToken.None));
    }

    private FzfOnDemandTerminal Create() => new(Open, TerminalColourDepth.Basic16, "message");

    private FzfTerminalOpened Open()
    {
        openings++;
        return new FzfTerminalOpened(real);
    }

    private sealed class ClosableTerminal : IFzfTerminal, IDisposable
    {
        public ScriptedTerminal Script { get; } = new(new TerminalSize(40, 10));

        public int Closings { get; private set; }

        public TerminalSize Size => Script.Size;

        public TerminalColourDepth ColourDepth => Script.ColourDepth;

        public ValueTask<FzfTerminalEvent> ReadEventAsync(CancellationToken cancellationToken) => Script.ReadEventAsync(cancellationToken);

        public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Script.WriteAsync(bytes, cancellationToken);

        public IDisposable EnterRawMode() => Script.EnterRawMode();

        public void Dispose() => Closings++;
    }
}
