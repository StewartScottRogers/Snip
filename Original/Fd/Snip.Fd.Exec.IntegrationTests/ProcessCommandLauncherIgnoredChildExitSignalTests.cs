using System.Runtime.InteropServices;

namespace Snip.Fd.Exec;

/// <summary>
/// The launcher in a process that ignores <c>SIGCHLD</c>, as a caller of the .NET API can (ADR-0480). It starts nothing there, so
/// ignoring the signal for the length of one call loses no program's end. No other test of this project runs meanwhile.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class ProcessCommandLauncherIgnoredChildExitSignalTests
{
    // Larger than struct sigaction.
    private const int SignalActionSize = 512;

    private const nint IgnoringHandler = 1;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task LaunchAsync_ProcessIgnoresChildExitSignal_StartsNothingSaysWhyAndLeavesTheSignalIgnored()
    {
        int signal = OperatingSystem.IsMacOS() ? 20 : 17;
        byte[] saved = new byte[SignalActionSize];
        Assert.AreEqual(0, ReadAction(signal, 0, saved));
        ProcessCommandLauncher launcher = new(Stream.Null, Stream.Null, writeEachCommandWhole: false);
        FdCommandOutcome outcome;
        nint found;
        try
        {
            SetHandler(signal, IgnoringHandler);
            outcome = await launcher.LaunchAsync(["git", "--version"], TestContext.CancellationToken);
        }
        finally
        {
            found = SetHandler(signal, IgnoringHandler);
            Assert.AreEqual(0, SetAction(signal, saved, 0));
        }

        Assert.AreEqual(IgnoringHandler, found);
        Assert.AreEqual(FdCommandOutcome.LaunchFailed("cannot run 'git': this process ignores SIGCHLD, so the end of the program could not be seen"), outcome);
    }

    [DllImport("libc", EntryPoint = "signal")]
    private static extern nint SetHandler(int signal, nint handler);

    [DllImport("libc", EntryPoint = "sigaction")]
    private static extern int ReadAction(int signal, nint newAction, [Out] byte[] currentAction);

    [DllImport("libc", EntryPoint = "sigaction")]
    private static extern int SetAction(int signal, byte[] newAction, nint currentAction);
}
