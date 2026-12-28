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
}
