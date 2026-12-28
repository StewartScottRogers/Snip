using System.Runtime.InteropServices;

namespace Snip.TerminalDevices;

[TestClass]
public sealed class ProcessExitSignalTests
{
    private int calledBeforeExit;

    [TestMethod]
    [DataRow(PosixSignal.SIGINT)]
    [DataRow(PosixSignal.SIGQUIT)]
    [DataRow(PosixSignal.SIGTERM)]
    [DataRow(PosixSignal.SIGHUP)]
    public void KeepsRunning_ASignalNobodyTakes_EndsTheProcessAfterTheCallback(PosixSignal signal)
    {
        bool keeps = Keeps(signal, ignoresInterrupt: false, takes: false);

        Assert.IsFalse(keeps);
        Assert.AreEqual(1, calledBeforeExit);
    }

    [TestMethod]
    [DataRow(PosixSignal.SIGQUIT)]
    [DataRow(PosixSignal.SIGTERM)]
    [DataRow(PosixSignal.SIGHUP)]
    public void KeepsRunning_InterruptsAreIgnored_AnotherSignalStillEndsTheProcess(PosixSignal signal)
    {
        bool keeps = Keeps(signal, ignoresInterrupt: true, takes: false);

        Assert.IsFalse(keeps);
        Assert.AreEqual(1, calledBeforeExit);
    }

    [TestMethod]
    public void KeepsRunning_AnIgnoredInterrupt_IsNotOfferedToTheProgram()
    {
        bool keeps = ProcessExitSignal.KeepsRunning(
            PosixSignal.SIGINT, () => calledBeforeExit++, () => true, _ => throw new InvalidOperationException());

        Assert.IsTrue(keeps);
        Assert.AreEqual(0, calledBeforeExit);
    }

    [TestMethod]
    [DataRow(PosixSignal.SIGINT)]
    [DataRow(PosixSignal.SIGTERM)]
    public void KeepsRunning_ASignalTheProgramTakes_LeavesTheProcessRunning(PosixSignal signal)
    {
        bool keeps = Keeps(signal, ignoresInterrupt: false, takes: true);

        Assert.IsTrue(keeps);
        Assert.AreEqual(0, calledBeforeExit);
    }

    private bool Keeps(PosixSignal signal, bool ignoresInterrupt, bool takes) =>
        ProcessExitSignal.KeepsRunning(signal, () => calledBeforeExit++, () => ignoresInterrupt, _ => takes);
}
