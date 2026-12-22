using Snip.Fzf.Finder.Loop;

namespace Snip.Fzf.Finder.Settings;

// FZF_NTH as fzf 0.76.0 exports it.
[TestClass]
public sealed class FzfNthTextTests
{
    [TestMethod]
    [DataRow("2", "2")]
    [DataRow("1..", "..")]
    [DataRow("..-1", "..")]
    [DataRow("..", "..")]
    [DataRow("-1", "-1")]
    [DataRow("-1..", "-1")]
    [DataRow("-1..-2", "-1")]
    [DataRow("2..,..3,-2..-1", "2..,..3,-2..")]
    public void Of_Ranges_SpellsThemAsFzfDoes(string option, string expected) =>
        Assert.AreEqual(expected, FzfNthText.Of(FinderRun.OptionsOf("--nth=" + option).Nth));

    [TestMethod]
    public void Of_NoRange_IsEmpty() => Assert.AreEqual(string.Empty, FzfNthText.Of([]));
}
