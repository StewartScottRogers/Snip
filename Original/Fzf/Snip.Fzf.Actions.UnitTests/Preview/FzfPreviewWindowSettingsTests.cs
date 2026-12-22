using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Preview;

/// <summary><see cref="FzfPreviewWindowSettings.NeedsPreviewer"/> is fzf 0.76.0's <c>mayTriggerPreview</c>, without <c>--listen</c>.</summary>
[TestClass]
public sealed class FzfPreviewWindowSettingsTests
{
    [TestMethod]
    [DataRow("seq", "x:up", true)]
    [DataRow("", "x:up", false)]
    [DataRow("", "x:up+preview(ls)", true)]
    [DataRow("", "x:change-preview(ls)", true)]
    [DataRow("", "x:transform(ls)", true)]
    [DataRow("", "x:bg-transform(ls)", true)]
    [DataRow("", "x:change-preview-window(up)+toggle-preview", false)]
    public void NeedsPreviewer_CommandOrBinding(string command, string binding, bool expected) =>
        Assert.AreEqual(expected, FzfPreviewWindowSettings.NeedsPreviewer(command, KeymapFixture.Build("--bind", binding)));

    [TestMethod]
    public void NeedsPreviewer_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPreviewWindowSettings.NeedsPreviewer(null!, KeymapFixture.Build()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPreviewWindowSettings.NeedsPreviewer(string.Empty, null!));
    }
}
