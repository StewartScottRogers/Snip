using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class GduUnportedOptionsTests
{
    [TestMethod]
    public void StopsTheRun_Export_IsFalse()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-" }));
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { Summarize = true, Top = 2, Depth = 1 }));
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-", Summarize = true, Top = 2, Depth = 1 }));
    }

    [TestMethod]
    public void StopsTheTerminalUi_OnlyWithAnOptionOfTheUi_IsTrue()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions()));
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { ArchiveBrowsing = true }));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { Mouse = true }));
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { CollapsePath = true }));
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { ChangeCwd = true }));
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { BrowseParentDirs = true }));
    }
}
