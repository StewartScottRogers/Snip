using Snip.Gdu.Tui.Actions;

namespace Snip.Gdu.Tui;

[TestClass]
public sealed class GduTuiKeysTests
{
    [TestMethod]
    public void NotYetPorted_LeavesOutEveryKeyInTheCatalogue()
    {
        foreach (HelpLine line in HelpLines.All.Where(line => line.ActionKey != '\0'))
        {
            bool isInCatalogue = KeyActionCatalogue.Find(line.ActionKey) is not null;

            Assert.AreEqual(!isInCatalogue, GduTuiKeys.NotYetPorted.Contains((line.Keys.Trim(), line.Description)), line.Description);
            Assert.AreEqual(isInCatalogue, GduTuiKeys.Ported.Contains((line.Keys.Trim(), line.Description)), line.Description);
        }
    }

    [TestMethod]
    public void Ported_HasTheKeysOfTheUiItself_AndNoHeadings()
    {
        Assert.IsTrue(GduTuiKeys.Ported.Any(key => key.Keys.Contains('q')));
        Assert.IsFalse(GduTuiKeys.Ported.Any(key => key.Keys.Length == 0));
    }
}
