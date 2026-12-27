using System.Runtime.InteropServices;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui;

[TestClass]
public sealed class GduTuiTests
{
    private readonly FakeMachine fake = new();

    [TestMethod]
    public void Browse_Q_ListsTheTreeAndGivesTheTerminalBack()
    {
        fake.Device.Input.Enqueue("Qj");

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        string written = fake.Device.Written.ToString();
        Assert.AreSequenceEqual(["/work/t"], outcome.PrintedLines);
        Assert.StartsWith(ScreenWriter.Enter, written);
        Assert.Contains("big.bin", written);
        Assert.EndsWith(ScreenWriter.Leave, written);
        Assert.AreSequenceEqual(["raw", "size", "restore", "stop size watch", "stop exit watch", "close"], fake.Device.Calls);
    }

    [TestMethod]
    public void Scan_RunsBesideTheUi_AndIsListedOnceDone()
    {
        using ManualResetEventSlim mayFinish = new();
        FixtureTree tree = new();
        ScanTreeLoad scan = new(
            filter =>
            {
                mayFinish.Wait();
                return tree.ScanWith(filter, "/work/t");
            },
            IncludeEverythingScanFilter.Instance,
            ["/work/t"]);
        fake.Device.OnRead = () =>
        {
            string written = fake.Device.Written.ToString();
            if (written.Contains("Scanning...", StringComparison.Ordinal))
            {
                mayFinish.Set();
            }

            if (written.Contains("big.bin", StringComparison.Ordinal))
            {
                fake.Device.Input.Enqueue("q");
            }
        };

        GduTuiOutcome outcome = new GduTui(new GduTuiOptions(), fake.Machine with { RunBeside = Task.Run }).Scan(scan, CancellationToken.None);

        Assert.IsTrue(outcome.ClearsProgressIndicator);
        Assert.IsNull(outcome.Error);
    }

    [TestMethod]
    public void ShowDisks_Q_ListsThemAndGivesTheTerminalBack()
    {
        FakeMountedDiskReader reader = new();
        TuiDisks source = new(reader.Read, (_, _) => throw new InvalidOperationException());
        fake.Device.Input.Enqueue("q");

        GduTuiOutcome outcome = new GduTui(new GduTuiOptions { Disks = source }, fake.Machine).ShowDisks(reader.Disks, CancellationToken.None);

        Assert.IsTrue(outcome.ClearsProgressIndicator);
        Assert.Contains("/dev/made-up1", fake.Device.Written.ToString());
    }

    [TestMethod]
    public void Browse_KeysInLaterReads_AreActedOnToo()
    {
        Queue<string> later = new(["", "j", "Q"]);
        fake.Device.OnRead = () => fake.Device.Input.Enqueue(later.Dequeue());

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.AreSequenceEqual(["/work/t"], outcome.PrintedLines);
        Assert.IsEmpty(later);
    }

    [TestMethod]
    public void Browse_Cancelled_Ends()
    {
        using CancellationTokenSource source = new();
        source.Cancel();

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), source.Token);

        Assert.IsTrue(outcome.ClearsProgressIndicator);
        Assert.IsEmpty(outcome.PrintedLines);
    }

    [TestMethod]
    public void Browse_NoTerminal_IsAnErrorWithItsReason()
    {
        TuiMachine withoutTerminal = fake.Machine with { OpenTerminal = () => throw new UnauthorizedAccessException("denied") };

        GduTuiOutcome outcome = new GduTui(new GduTuiOptions(), withoutTerminal).Browse(new TreeLoadResult(null, "x"), CancellationToken.None);

        Assert.AreEqual("denied", outcome.Error);
    }

    [TestMethod]
    public void Browse_RawModeRefused_ClosesTheTerminalAndIsAnError()
    {
        fake.Device.RefusesRawMode = true;

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(null, "x"), CancellationToken.None);

        Assert.AreEqual("refused", outcome.Error);
        Assert.AreSequenceEqual(["raw", "restore", "stop size watch", "stop exit watch", "close"], fake.Device.Calls);
    }

    [TestMethod]
    public void Browse_AnotherFailure_IsNotHidden()
    {
        TuiMachine broken = fake.Machine with { OpenTerminal = () => throw new InvalidOperationException() };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => new GduTui(new GduTuiOptions(), broken).Browse(new TreeLoadResult(null, "x"), CancellationToken.None));
    }

    [TestMethod]
    public void Browse_QuitAfterFollowingADirectory_MovesBackToTheStartDirectory()
    {
        fake.Device.Input.Enqueue("jlq");

        Following().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.AreSequenceEqual(["/work/t", "/work/t/a", "/start"], fake.WorkingDirectories);
    }

    [TestMethod]
    public void Browse_ExceptionAfterFollowingADirectory_MovesBackToTheStartDirectory()
    {
        fake.Device.OnRead = () =>
        {
            if (fake.WorkingDirectories.Count > 0)
            {
                throw new InvalidOperationException();
            }
        };

        Assert.ThrowsExactly<InvalidOperationException>(
            () => Following().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None));

        Assert.AreSequenceEqual(["/work/t", "/start"], fake.WorkingDirectories);
    }

    [TestMethod]
    public void Browse_StartDirectoryClosedByTheEnd_StaysAndEnds()
    {
        fake.ClosedDirectory = "/start";
        fake.Device.Input.Enqueue("q");

        GduTuiOutcome outcome = Following().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.IsNull(outcome.Error);
        Assert.AreSequenceEqual(["/work/t", "/start"], fake.WorkingDirectories);
    }

    [TestMethod]
    public void Browse_StartDirectoryThatCannotBeRead_IsNotMovedBackTo()
    {
        fake.ReadStartDirectory = () => throw new IOException("deleted");
        fake.Device.Input.Enqueue("q");

        Following().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.AreSequenceEqual(["/work/t"], fake.WorkingDirectories);
    }

    [TestMethod]
    [DataRow(PosixSignal.SIGINT)]
    [DataRow(PosixSignal.SIGTERM)]
    [DataRow(PosixSignal.SIGHUP)]
    [DataRow(PosixSignal.SIGQUIT)]
    public void Browse_ASignalOffWindows_EndsTheUiAndGivesTheTerminalBack(PosixSignal signal)
    {
        fake.IsWindows = false;
        fake.Device.OnRead = () => fake.RaiseSignal(signal);

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.IsTrue(outcome.ClearsProgressIndicator);
        Assert.IsFalse(outcome.HasLostTerminal);
        Assert.EndsWith(ScreenWriter.Leave, fake.Device.Written.ToString());
    }

    [TestMethod]
    public void Browse_ASignalOnAPage_EndsTheUiWithoutAsking()
    {
        fake.IsWindows = false;
        fake.Device.Input.Enqueue("?");
        fake.Device.OnRead = () => fake.RaiseSignal(PosixSignal.SIGTERM);

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.IsTrue(outcome.ClearsProgressIndicator);
    }

    [TestMethod]
    public void Browse_TheTerminalHangsUp_EndsWithTheTerminalLost()
    {
        fake.Device.OnRead = () => throw new EndOfStreamException();

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.IsTrue(outcome.HasLostTerminal);
        Assert.IsEmpty(outcome.PrintedLines);
    }

    [TestMethod]
    public void Browse_ASignalAndALostTerminalAtOnce_EndsByTheSignal()
    {
        fake.IsWindows = false;
        fake.Device.OnRead = () =>
        {
            fake.RaiseSignal(PosixSignal.SIGHUP);
            throw new EndOfStreamException();
        };

        GduTuiOutcome outcome = NewTui().Browse(new TreeLoadResult(FixtureTree.Scan("/work/t"), null), CancellationToken.None);

        Assert.IsFalse(outcome.HasLostTerminal);
        Assert.IsTrue(outcome.ClearsProgressIndicator);
    }

    private GduTui NewTui() => new(new GduTuiOptions(), fake.Machine);

    private GduTui Following() => new(new GduTuiOptions { ChangesWorkingDirectory = true }, fake.Machine);
}
