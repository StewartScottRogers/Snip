using Snip.SideEffects;

namespace Snip.Bat.Pager.Builtin;

[TestClass]
public sealed class BuiltinPagerTests
{
    private static readonly string[] TakenAndGivenBack = ["raw", "unwatch size", "restore", "unwatch", "close"];

    [TestMethod]
    public void TryShow_QuitWithQ_TakesTheTerminalAndGivesItBack()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("hello", "q");

        bool shown = Pager(terminal).TryShow(output => output.Write("hello\n"));

        Assert.IsTrue(shown);
        CollectionAssert.AreEqual(TakenAndGivenBack, terminal.Events);
        Assert.AreEqual("\x1b[?1049h\x1b[?1000h\x1b[?1006h\x1b[?25l", terminal.Written[0]);
        Assert.AreEqual("\x1b[0m\x1b[?25h\x1b[?1006l\x1b[?1000l\x1b[?1049l", terminal.Written[^1]);
        Assert.Contains("\x1b[2Jhello\r\n\x1b[0m\x1b[4;1H\x1b[2;40;37msnip ", terminal.Screen);
    }

    [TestMethod]
    public void TryShow_CtrlC_Quits()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("hello", "\x03").Type("never shown", "x");

        _ = Pager(terminal).TryShow(output => output.Write("hello"));

        CollectionAssert.AreEqual(TakenAndGivenBack, terminal.Events);
    }

    [TestMethod]
    public void TryShow_WhereTheTerminalIsRefused_OpensAndPrintsNothing()
    {
        FakePagerTerminal terminal = new();
        bool printed = false;
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        _ = Assert.ThrowsExactly<SideEffectRefusedException>(() => Pager(terminal).TryShow(_ => printed = true));

        Assert.IsFalse(printed);
        Assert.AreEqual(0, terminal.Opened);
        Assert.IsEmpty(terminal.Written);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void TryShow_NoTerminalToOpen_SaysSoAndPrintsNothing(bool denied)
    {
        FakePagerTerminal terminal = new() { OpenFailure = denied ? new UnauthorizedAccessException() : new IOException() };
        bool printed = false;

        Assert.IsFalse(Pager(terminal).TryShow(_ => printed = true));
        Assert.IsFalse(printed);
    }

    [TestMethod]
    public void TryShow_TerminalRefusesRawMode_RestoresItAndThrows()
    {
        FakePagerTerminal terminal = new() { EnterFailure = new IOException("no VT") };

        _ = Assert.ThrowsExactly<IOException>(() => Pager(terminal).TryShow(_ => { }));

        CollectionAssert.AreEqual(new[] { "raw", "restore", "unwatch", "close" }, terminal.Events);
    }

    [TestMethod]
    public void TryShow_PrintingFails_RestoresTheTerminalAndThrowsTheFailure()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("never shown", "x");

        InvalidOperationException thrown = Assert.ThrowsExactly<InvalidOperationException>(() => Pager(terminal).TryShow(_ => throw new InvalidOperationException("broken")));

        Assert.AreEqual("broken", thrown.Message);
        CollectionAssert.AreEqual(TakenAndGivenBack, terminal.Events);
    }

    [TestMethod]
    public void TryShow_PrintingStopsAtARuntimeError_KeepsPagingAndReportsNothing()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("before", "j");

        bool shown = Pager(terminal).TryShow(output =>
        {
            output.Write("before\n");
            throw new BatErrorException("'x': No such file or directory (os error 2)");
        });

        Assert.IsTrue(shown);
    }

    [TestMethod]
    public void TryShow_Cancelled_RestoresTheTerminal()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("never shown", "x");
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        _ = Assert.ThrowsExactly<OperationCanceledException>(() => new BuiltinPager(terminal, "snip", cancellation.Token).TryShow(_ => { }));

        CollectionAssert.AreEqual(TakenAndGivenBack, terminal.Events);
    }

    [TestMethod]
    public void TryShow_TerminalGone_Ends()
    {
        FakePagerTerminal terminal = new() { ReadFailure = new EndOfStreamException(), FailsToLeave = true };

        Assert.IsTrue(Pager(terminal).TryShow(_ => { }));
        CollectionAssert.AreEqual(TakenAndGivenBack, terminal.Events);
    }

    [TestMethod]
    public void TryShow_QuitWhileStillPrinting_FailsTheNextWrite()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("more", "q");
        using ManualResetEventSlim stopped = new();

        _ = Pager(terminal).TryShow(output =>
        {
            try
            {
                while (true)
                {
                    output.Write("more\n");
                    Thread.Yield();
                }
            }
            catch (IOException)
            {
                stopped.Set();
            }
        });

        Assert.IsTrue(stopped.Wait(TimeSpan.FromSeconds(60)));
    }

    [TestMethod]
    public void TryShow_ProcessAboutToExit_GivesTheTerminalBackOnce()
    {
        FakePagerTerminal terminal = new FakePagerTerminal().Type("x", "q");

        _ = Pager(terminal).TryShow(output => output.Write("x"));
        terminal.BeforeExit!();

        Assert.ContainsSingle(entry => entry == "restore", terminal.Events);
    }

    [TestMethod]
    public void TryShow_TerminalResizes_WrapsAgain()
    {
        FakePagerTerminal terminal = new() { Size = null };
        _ = terminal.Type("abcd\r\n", "q");

        _ = Pager(terminal).TryShow(output =>
        {
            output.Write("abcdefgh\n");
            terminal.ResizeTo(4, 5);
        });

        Assert.Contains("abcd\r\nefgh\r\n", terminal.Screen);
    }

    [TestMethod]
    public void TryShow_TerminalThatDoesNotTellItsSize_IsTakenAsEightyByTwentyFour()
    {
        FakePagerTerminal terminal = new() { Size = null };

        _ = Pager(terminal).TryShow(_ => { });

        Assert.Contains("\x1b[24;1H", terminal.Screen);
    }

    private static BuiltinPager Pager(FakePagerTerminal terminal) => new(terminal, "snip", CancellationToken.None);
}
