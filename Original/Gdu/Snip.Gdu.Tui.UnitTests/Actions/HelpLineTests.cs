namespace Snip.Gdu.Tui.Actions;

[TestClass]
public sealed class HelpLineTests
{
    [TestMethod]
    [DataRow('d', true, false, " (disabled)")]
    [DataRow('e', false, true, " (disabled/filter)")]
    [DataRow('D', true, true, " (disabled)")]
    [DataRow('d', false, false, "")]
    [DataRow('a', true, true, "")]
    public void DisabledMark_Deletion_IsGdus(char key, bool isDisabled, bool isDisabledByFilter, string expected) =>
        Assert.AreEqual(expected, HelpLine.DisabledMark(key, new GduTuiOptions { DeletionIsDisabled = isDisabled, DeletionIsDisabledByTimeFilter = isDisabledByFilter }));

    [TestMethod]
    [DataRow('b', " (disabled)")]
    [DataRow('o', " (disabled)")]
    [DataRow('v', " (disabled)")]
    public void DisabledMark_LaunchingAndViewing_AreGdus(char key, string expected)
    {
        Assert.AreEqual(expected, HelpLine.DisabledMark(key, new GduTuiOptions { LaunchingIsDisabled = true, ViewingIsDisabled = true }));
        Assert.AreEqual(string.Empty, HelpLine.DisabledMark(key, new GduTuiOptions()));
    }

    [TestMethod]
    public void Mark_AKeyWithoutAnAction_IsNotPorted()
    {
        Assert.AreEqual(" (not ported)", new HelpLine("", "", '\u0001').Mark(new GduTuiOptions()));
        Assert.AreEqual(string.Empty, new HelpLine("", "", 'a').Mark(new GduTuiOptions()));
    }
}
