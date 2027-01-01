namespace Snip.Gdu.Tui;

[TestClass]
public sealed class GduTuiKeysTests
{
    [TestMethod]
    public void All_HasTheKeysOfTheUiItself_AndNoHeadings()
    {
        Assert.IsTrue(GduTuiKeys.All.Any(key => key.Keys.Contains('q')));
        Assert.IsFalse(GduTuiKeys.All.Any(key => key.Keys.Length == 0));
    }
}
