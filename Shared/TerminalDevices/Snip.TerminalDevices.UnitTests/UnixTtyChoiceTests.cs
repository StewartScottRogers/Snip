using Microsoft.VisualStudio.TestTools.UnitTesting;
using Snip.TerminalDevices.Unix;

namespace Snip.TerminalDevices.UnitTests;

/// <summary>Which terminal device is opened for <c>--tty-default</c> and <c>--no-tty-default</c>.</summary>
[TestClass]
public sealed class UnixTtyChoiceTests
{
    [TestMethod]
    [DataRow("/dev/tty", false, "/dev/pts/1", "/dev/tty", DisplayName = "the default stays")]
    [DataRow("/dev/pts/7", true, "/dev/pts/1", "/dev/pts/7", DisplayName = "a named terminal is taken")]
    [DataRow("notes.txt", false, "/dev/pts/1", "/dev/pts/1", DisplayName = "a name that is no terminal is not opened")]
    [DataRow("", true, "/dev/pts/1", "/dev/pts/1", DisplayName = "no name takes standard error's")]
    [DataRow("", false, null, "/dev/tty", DisplayName = "standard error on no terminal")]
    public void ChooseTheDevice(string named, bool isTerminal, string? standardError, string chosen) =>
        Assert.AreEqual(chosen, UnixTtyChoice.Choose(named, _ => isTerminal, () => standardError));
}
