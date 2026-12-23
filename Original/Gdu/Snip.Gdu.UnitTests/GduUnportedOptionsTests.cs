using Snip.Gdu.Options;

namespace Snip.Gdu;

[TestClass]
public sealed class GduUnportedOptionsTests
{
    [TestMethod]
    public void StopsTheStart_Defaults_IsFalse()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheStart(new GduOptions()));
        Assert.IsTrue(GduUnportedOptions.StopsTheStart(new GduOptions { LogFile = "-" }));
    }

    [TestMethod]
    public void StopsTheRun_Export_IsFalse()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-" }, windows: false));
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { Summarize = true, Top = 2, Depth = 1 }, windows: false));
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-", Summarize = true, Top = 2, Depth = 1 }, windows: false));
    }

    [TestMethod]
    public void StopsTheTerminalUi_OnlyWithAnOptionOfTheUi_IsTrue()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheTerminalUi(new GduOptions(), windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { ArchiveBrowsing = true }, windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { Mouse = true }, windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { CollapsePath = true }, windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { ChangeCwd = true }, windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheTerminalUi(new GduOptions { BrowseParentDirs = true }, windows: false));
    }
}
