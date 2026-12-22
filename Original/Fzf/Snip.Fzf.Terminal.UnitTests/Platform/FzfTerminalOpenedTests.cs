using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.Fzf.Terminal.UnitTests.Input;

namespace Snip.Fzf.Terminal.UnitTests.Platform;

[TestClass]
public sealed class FzfTerminalOpenedTests
{
    [TestMethod]
    public void Dispose_ControllingTerminal_RestoresIt()
    {
        FakeTerminalDevice device = new(new ManualClock());
        FzfTerminalOpening opening = ControllingTerminal.Open(
            () => device, (_, _) => new FakeTerminalDevice.Watch(() => { }), () => TerminalColourDepth.Basic16, _ => null, TimeProvider.System);

        ((FzfTerminalOpened)opening).Terminal.EnterRawMode();
        ((FzfTerminalOpened)opening).Dispose();

        Assert.Contains("restore", device.Calls);
    }

    [TestMethod]
    public void Dispose_TerminalThatIsNotDisposable_DoesNothing()
    {
        ScriptedTerminal terminal = new(new TerminalSize(80, 24));

        new FzfTerminalOpened(terminal).Dispose();

        Assert.IsEmpty(terminal.Writes);
    }
}
