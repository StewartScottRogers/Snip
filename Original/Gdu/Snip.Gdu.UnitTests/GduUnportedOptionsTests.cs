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
    public void StopsTheRun_ExportUncut_IsFalse()
    {
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-" }, windows: false));
        Assert.IsFalse(GduUnportedOptions.StopsTheRun(new GduOptions { Summarize = true, Top = 2, Depth = 1 }, windows: false));
        Assert.IsTrue(GduUnportedOptions.StopsTheRun(new GduOptions { OutputFile = "-", Depth = 1 }, windows: true));
    }
}
