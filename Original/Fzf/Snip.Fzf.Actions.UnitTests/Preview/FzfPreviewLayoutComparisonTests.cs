using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>The comparison gives what fzf 0.76.0's <c>previewOpts.compare</c> (<c>src/options.go</c>) gives.</summary>
[TestClass]
public sealed class FzfPreviewLayoutComparisonTests
{
    private static FzfPreviewWindowSpec Layout(string layout) =>
        FzfPreviewWindowSpec.Default(FzfBorderStyle.Rounded).Apply(layout, FzfBorderStyle.Rounded);

    [TestMethod]
    [DataRow("", "", "None")]
    [DataRow("", "cycle,follow", "None")]
    [DataRow("+{2}/2", "+{2}/2", "None")]
    [DataRow("", "wrap", "Text")]
    [DataRow("wrap", "wrap-word", "Text")]
    [DataRow("", "~2", "Text")]
    [DataRow("", "noinfo", "Text")]
    [DataRow("+1", "+2", "Text")]
    [DataRow("", "40%", "Window")]
    [DataRow("", "up", "Window")]
    [DataRow("", "border-none", "Window")]
    [DataRow("", "hidden", "Window")]
    [DataRow("", "<90(up)", "Window")]
    [DataRow("<90(up)", "<80(up)", "Window")]
    [DataRow("<90(up)", "down,<90(up)", "Window")]
    [DataRow("<90(up)", "<90(down)", "None")]
    [DataRow("<90(up)", "", "None")]
    public void Compare_MainLayoutInUse(string before, string after, string expected) =>
        Assert.AreEqual(expected, FzfPreviewLayoutComparison.Compare(Layout(before), null, Layout(after)).ToString());

    [TestMethod]
    [DataRow("<90(up)", "<90(up)", "None")]
    [DataRow("<90(up)", "wrap,<90(up,nowrap)", "None")]
    [DataRow("<90(up)", "<90(up,wrap)", "Text")]
    [DataRow("<90(up)", "<90(down)", "Window")]
    [DataRow("<90(up)", "<80(up)", "Window")]
    [DataRow("<90(up)", "", "Window")]
    [DataRow("<90(up)", "up", "None")]
    public void Compare_AlternativeInUse(string before, string after, string expected)
    {
        FzfPreviewWindowSpec layout = Layout(before);

        Assert.AreEqual(expected, FzfPreviewLayoutComparison.Compare(layout, layout.Alternative, Layout(after)).ToString());
    }
}
