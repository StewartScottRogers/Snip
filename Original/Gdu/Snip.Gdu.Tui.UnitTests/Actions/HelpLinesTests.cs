namespace Snip.Gdu.Tui.Actions;

[TestClass]
public sealed class HelpLinesTests
{
    [TestMethod]
    public void All_KeysTakeGdusColumns()
    {
        foreach (HelpLine line in HelpLines.All)
        {
            Assert.IsTrue(line.Keys.Length is 0 or 21, line.Description);
        }
    }

    [TestMethod]
    public void IsNotYetPorted_IsAKeyWithoutAnAction()
    {
        Assert.IsTrue(new HelpLine("", "", '\u0001').IsNotYetPorted);
        Assert.IsFalse(new HelpLine("", "", 'I').IsNotYetPorted);
        Assert.IsFalse(new HelpLine("", "").IsNotYetPorted);
    }
}
