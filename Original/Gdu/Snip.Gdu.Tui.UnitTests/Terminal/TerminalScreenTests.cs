using System.Runtime.InteropServices;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui.Terminal;

[TestClass]
public sealed class TerminalScreenTests
{
    private readonly FakeMachine fake = new();

    [TestMethod]
    public void Size_IsReadAgainOnlyAfterASignal()
    {
        using TerminalScreen screen = Open();
        TerminalDeviceSize first = screen.Size;
        fake.Device.SizeNow = new TerminalDeviceSize(100, 30);

        TerminalDeviceSize unchanged = screen.Size;
        fake.Device.RaiseSizeSignal();

        Assert.AreEqual(new TerminalDeviceSize(80, 10), first);
        Assert.AreEqual(first, unchanged);
        Assert.AreEqual(new TerminalDeviceSize(100, 30), screen.Size);
    }

    [TestMethod]
    public void Size_Unknown_Is80By24()
    {
        fake.Device.SizeNow = null;
        using TerminalScreen screen = Open();

        Assert.AreEqual(new TerminalDeviceSize(80, 24), screen.Size);
    }

    [TestMethod]
    public void ReadKeys_NothingAfterAnEscape_IsTheEscapeKey()
    {
        using TerminalScreen screen = Open();
        fake.Device.Input.Enqueue("\e");

        IReadOnlyList<KeyPress> atOnce = screen.ReadKeys();

        Assert.IsEmpty(atOnce);
        Assert.AreSequenceEqual([new KeyPress(KeyKind.Escape)], screen.ReadKeys());
    }

    [TestMethod]
    public void Show_TheSameFrameTwice_WritesItOnce()
    {
        using TerminalScreen screen = Open();
        ScreenBuffer frame = new(2, 1);
        frame.Put(0, 0, new StyledText().Append("x", default), 2);
        screen.Show(frame);
        int length = fake.Device.Written.Length;

        screen.Show(frame);

        Assert.AreEqual(length, fake.Device.Written.Length);
    }

    [TestMethod]
    public void BeforeExit_GivesTheTerminalBackOnce_AndNothingMoreIsDrawn()
    {
        using TerminalScreen screen = Open();

        fake.BeforeExit();
        screen.Show(new ScreenBuffer(2, 1));
        screen.Dispose();

        Assert.EndsWith(ScreenWriter.Leave, fake.Device.Written.ToString());
        Assert.HasCount(1, fake.Device.Calls.FindAll(call => call == "restore"));
        Assert.IsFalse(fake.IgnoresInterrupt());
    }

    [TestMethod]
    public void Signals_OffWindows_AreKeptInTheirOrderForTheUi_AndTheTerminalStaysTaken()
    {
        fake.IsWindows = false;
        using TerminalScreen screen = Open();

        bool[] keeps = [.. new[] { PosixSignal.SIGINT, PosixSignal.SIGTERM, PosixSignal.SIGHUP, PosixSignal.SIGQUIT }.Select(fake.RaiseSignal)];

        List<bool> interrupts = [];
        while (screen.TryTakeSignal(out bool isInterrupt))
        {
            interrupts.Add(isInterrupt);
        }

        Assert.AreSequenceEqual([true, true, true, true], keeps);
        Assert.AreSequenceEqual([true, false, false, false], interrupts);
        Assert.DoesNotContain("restore", fake.Device.Calls);
    }

    [TestMethod]
    public void Signals_OnWindows_AreLeftToEndTheProcess()
    {
        using TerminalScreen screen = Open();

        Assert.IsFalse(fake.RaiseSignal(PosixSignal.SIGTERM));
        Assert.IsFalse(screen.TryTakeSignal(out _));
    }

    [TestMethod]
    public void Show_TheTerminalWasClosed_IsLost_AndGivingItBackDoesNotFail()
    {
        using TerminalScreen screen = Open();
        fake.Device.RefusesWrites = true;
        ScreenBuffer frame = new(2, 1);
        frame.Put(0, 0, new StyledText().Append("x", default), 2);

        screen.Show(frame);
        screen.Dispose();

        Assert.IsTrue(screen.IsLost);
        Assert.Contains("restore", fake.Device.Calls);
    }

    [TestMethod]
    public void ReadKeys_TheTerminalHasHungUp_IsLost()
    {
        using TerminalScreen screen = Open();
        fake.Device.OnRead = () => throw new EndOfStreamException();

        IReadOnlyList<KeyPress> keys = screen.ReadKeys();

        Assert.IsEmpty(keys);
        Assert.IsTrue(screen.IsLost);
    }

    /// <summary>The mouse is on while the UI has the terminal, and off however the terminal is given back.</summary>
    [TestMethod]
    public void Mouse_IsOnWhileTheUiHasTheTerminal_AndOffWhenItIsGivenBackOrTheProcessEnds()
    {
        const string On = "\e[?1000l\e[?1002l\e[?1003l\e[?1006l\e[?1000h\e[?1002h\e[?1003h\e[?1006h";
        const string Off = "\e[?1000l\e[?1002l\e[?1003l\e[?1006l";
        using TerminalScreen screen = new(fake.Device, fake.Machine, usesMouse: true);
        string taken = fake.Device.Written.ToString();
        fake.Device.Written.Clear();

        screen.TryGiveBackWhile(() => fake.Device.Written.Append("child"));
        string lent = fake.Device.Written.ToString();
        fake.Device.Written.Clear();
        fake.BeforeExit();

        Assert.AreEqual(ScreenWriter.Enter + On, taken);
        Assert.AreEqual(Off + ScreenWriter.Leave + "child" + ScreenWriter.Enter + On, lent);
        Assert.AreEqual(Off + ScreenWriter.Leave, fake.Device.Written.ToString());
    }

    [TestMethod]
    public void Mouse_NotAskedFor_IsNeverTouched()
    {
        Open().Dispose();

        Assert.AreEqual(ScreenWriter.Enter + ScreenWriter.Leave, fake.Device.Written.ToString());
    }

    private TerminalScreen Open() => new(fake.Device, fake.Machine);

    [TestMethod]
    public void TryGiveBackWhile_RestoresTheTerminalThenTakesItAgainAndDrawsItWhole()
    {
        using TerminalScreen screen = Open();
        ScreenBuffer frame = new(2, 1);
        frame.Put(0, 0, new StyledText().Append("x", default), 2);
        screen.Show(frame);
        fake.Device.Calls.Clear();
        fake.Device.Written.Clear();
        bool ignoredInterrupt = false;

        bool isTaken = screen.TryGiveBackWhile(() =>
        {
            fake.Device.Calls.Add("work");
            fake.Device.Written.Append("child");
            ignoredInterrupt = fake.IgnoresInterrupt();
        });
        screen.Show(frame);

        Assert.IsTrue(isTaken);
        Assert.AreSequenceEqual(["restore", "work", "raw"], fake.Device.Calls);
        Assert.StartsWith(ScreenWriter.Leave + "child" + ScreenWriter.Enter, fake.Device.Written.ToString());
        Assert.EndsWith("x", fake.Device.Written.ToString());
        Assert.IsTrue(ignoredInterrupt);
        Assert.IsTrue(fake.IgnoresInterrupt());
        fake.Clock.Advance(TerminalScreen.LateInterrupt);
        Assert.IsFalse(fake.IgnoresInterrupt());
    }

    [TestMethod]
    public void TryGiveBackWhile_TheTerminalCannotBeTakenAgain_StaysGivenBack()
    {
        using TerminalScreen screen = Open();

        bool isTaken = screen.TryGiveBackWhile(() => fake.Device.RefusesRawMode = true);
        screen.Show(new ScreenBuffer(2, 1));

        Assert.IsFalse(isTaken);
        Assert.EndsWith(ScreenWriter.Leave, fake.Device.Written.ToString());
    }

    [TestMethod]
    public void TryGiveBackWhile_TheWorkFails_LeavesTheTerminalGivenBack()
    {
        using TerminalScreen screen = Open();

        Assert.ThrowsExactly<InvalidOperationException>(() => screen.TryGiveBackWhile(() => throw new InvalidOperationException()));

        Assert.EndsWith(ScreenWriter.Leave, fake.Device.Written.ToString());
        Assert.IsFalse(fake.IgnoresInterrupt());
    }
}
