namespace Snip.Fzf.Session.Selection;

[TestClass]
public sealed class FzfTrackingTests
{
    [TestMethod]
    public void States_EachKind_ReportsWhatItIs()
    {
        FzfTracking disabled = FzfTracking.Disabled;
        FzfTracking global = FzfTracking.Global;
        FzfTracking current = FzfTracking.Current(4);

        Assert.IsTrue(disabled.IsDisabled && !disabled.IsGlobal && !disabled.IsCurrent);
        Assert.IsTrue(!global.IsDisabled && global.IsGlobal && !global.IsCurrent);
        Assert.IsTrue(!current.IsDisabled && !current.IsGlobal && current.IsCurrent);
        Assert.AreEqual(4, current.ItemIndex);
        Assert.AreEqual(global, FzfTracking.Current(null));
    }
}
