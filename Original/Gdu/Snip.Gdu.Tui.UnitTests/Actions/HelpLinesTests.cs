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
    public void All_EveryKeyWithAnActionHasItInTheCatalogue()
    {
        foreach (HelpLine line in HelpLines.All.Where(line => line.ActionKey != '\0'))
        {
            Assert.IsNotNull(KeyActionCatalogue.Find(line.ActionKey), line.Description);
        }
    }
}
