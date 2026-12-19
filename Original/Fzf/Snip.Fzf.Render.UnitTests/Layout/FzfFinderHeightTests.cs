using static Snip.Fzf.Render.Layout.FzfLayoutText;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// <c>--height</c> and <c>--min-height</c> beyond the measured screens (<see cref="FzfScreenLayoutMeasuredTests"/>), as
/// fzf 0.76.0's <c>postProcessOptions</c> and <c>evaluateHeight</c> work them out.
/// </summary>
[TestClass]
public sealed class FzfFinderHeightTests
{
    [TestMethod]
    [DataRow("", -10)]
    [DataRow("--height=5", -10)]
    [DataRow("--height=5 --min-height=7", 7)]
    [DataRow("--height=20%", 12)]
    [DataRow("--height=20% --info=inline", 11)]
    [DataRow("--height=20% --border --list-border --input-border", 18)]
    [DataRow("--height=20% --header=A\nB --header-border", 16)]
    [DataRow("--height=20% --header-lines=1 --header-lines-border=bottom", 14)]
    [DataRow("--height=20% --preview=x --preview-window=up", 24)]
    [DataRow("--height=20% --preview=x --preview-window=up,hidden", 24)]
    [DataRow("--height=20% --preview=x --preview-window=up,0", 12)]
    [DataRow("--height=20% --preview=x --preview-window=down", 12)]
    [DataRow("--height=20% --preview-window=up", 12)]
    [DataRow("--height=20% --margin=1,0,2 --padding=3,0,4", 22)]
    public void MinimumHeight_Options_CountsTheLinesFzfAdds(string options, int lines)
    {
        Assert.AreEqual(lines, FzfFinderHeight.MinimumHeight(SettingsOf(options)));
    }

    [TestMethod]
    public void Rows_FullScreen_TakesTheWholeTerminal()
    {
        Assert.AreEqual(37, FzfFinderHeight.Rows(37, FzfLayoutSettings.Default));
    }

    [TestMethod]
    [DataRow("--height=2", 3)]
    [DataRow("--height=2 --info=inline", 2)]
    [DataRow("--height=2 --border", 5)]
    [DataRow("--height=2 --preview=x --preview-window=down", 6)]
    [DataRow("--height=2 --preview=x --preview-window=down,border-line", 5)]
    [DataRow("--height=50", 24)]
    public void Rows_FixedHeight_KeepsTheLinesFzfNeedsWithinTheTerminal(string options, int rows)
    {
        Assert.AreEqual(rows, FzfFinderHeight.Rows(24, SettingsOf(options)));
    }

    [TestMethod]
    public void Rows_NullSettings_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfFinderHeight.Rows(24, null!));
    }
}
