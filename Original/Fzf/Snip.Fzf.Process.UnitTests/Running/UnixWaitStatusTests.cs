namespace Snip.Fzf.Process.Running;

[TestClass]
public sealed class UnixWaitStatusTests
{
    [TestMethod]
    [DataRow(0x0000, 0)]
    [DataRow(0x0300, 3)]
    [DataRow(0xFF00, 255)]
    [DataRow(0x0009, 137)]
    [DataRow(0x008B, 139)] // SIGSEGV with a core dump.
    public void ExitCode_OfAWaitStatus_IsWhatAShellShows(int status, int expected) =>
        Assert.AreEqual(expected, UnixWaitStatus.ExitCode(status));
}
