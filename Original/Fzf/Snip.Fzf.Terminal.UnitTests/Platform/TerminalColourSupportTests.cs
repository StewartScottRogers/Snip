using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf.Terminal.UnitTests.Platform;

[TestClass]
public sealed class TerminalColourSupportTests
{
    [TestMethod]
    [DataRow("xterm-256color", null, TerminalColourDepth.Extended256)]
    [DataRow("alacritty", 257, TerminalColourDepth.Extended256)]
    [DataRow("xterm", 16, TerminalColourDepth.Basic16)]
    [DataRow("xterm", null, TerminalColourDepth.Basic16)]
    [DataRow(null, null, TerminalColourDepth.Basic16)]
    public void OnUnix_FollowsTermThenTput(string? term, int? tputColours, TerminalColourDepth expected) =>
        Assert.AreEqual(expected, TerminalColourSupport.OnUnix(name => name == "TERM" ? term : null, () => tputColours));

    [TestMethod]
    [DataRow(null, null, TerminalColourDepth.Extended256)]
    [DataRow("", "enable", TerminalColourDepth.Extended256)]
    [DataRow("12", null, TerminalColourDepth.Basic16)]
    [DataRow(null, "disable", TerminalColourDepth.Basic16)]
    public void OnWindows_Is256UnlessConEmuOrTcellSaysNot(string? conEmuPid, string? tcellTrueColor, TerminalColourDepth expected) =>
        Assert.AreEqual(expected, TerminalColourSupport.OnWindows(name => name == "ConEmuPID" ? conEmuPid : tcellTrueColor));
}
