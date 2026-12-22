using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The mouse on the preview of <c>seq 5 | fzf --preview 'seq 100'</c>, measured as <see cref="MouseHarness"/> says.</summary>
[TestClass]
public sealed class FzfPreviewDragTests
{
    private static readonly TerminalSize Screen = new(60, 14);

    [TestMethod]
    public async Task HandleAsync_WheelOverThePreview_RunsThePreviewBindings()
    {
        MouseHarness finder = Finder(string.Empty);

        await finder.PlayAsync("W:45:5 S:45:5 w:45:5 W:31:1");

        CollectionAssert.AreEqual(new[] { "preview-down", "preview-down", "preview-up" }, finder.Log);
        Assert.AreEqual("1", finder.Accepted);
    }

    [TestMethod]
    [DataRow("d:45:8 g:45:5 u:45:5", 3, DisplayName = "up")]
    [DataRow("d:45:8 g:45:5 g:45:6 u:45:6", 2, DisplayName = "up and back")]
    [DataRow("d:45:8 g:45:5 u:45:5 g:45:2", 3, DisplayName = "let go")]
    [DataRow("d:45:8 g:45:1 g:45:4", 7, DisplayName = "fzf skips the drag after the screen's top row")]
    public async Task HandleAsync_DragOfThePreviewsText_ScrollsIt(string script, int offset)
    {
        MouseHarness finder = Finder(string.Empty);

        await finder.PlayAsync(script);

        Assert.AreEqual(offset, finder.Finder.Offset);
        Assert.AreEqual("1", finder.Accepted);
    }

    [TestMethod]
    [DataRow("", "d:59:10", 64, false)]
    [DataRow("right,~2", "d:59:10", 61, false)]
    [DataRow("right,~2", "d:59:10 g:59:13", 90, true)]
    [DataRow("", "d:59:10 g:10:30", 88, true, DisplayName = "off the window")]
    [DataRow("", "d:59:10 u:59:10 g:20:2", 64, false, DisplayName = "let go")]
    public async Task HandleAsync_DragOfThePreviewsScrollBar_ShowsThatPart(string window, string script, int offset, bool follows)
    {
        MouseHarness finder = Finder(window);

        await finder.PlayAsync(script);

        Assert.AreEqual(offset, finder.Finder.Offset);
        Assert.AreEqual(follows, finder.Finder.Follows);
    }

    [TestMethod]
    public async Task HandleAsync_PressWhereAShortPreviewsScrollBarWouldBe_DoesNothing()
    {
        MouseHarness finder = Finder(string.Empty);
        finder.Finder.LineCount = 5;

        await finder.PlayAsync("d:59:10");

        Assert.AreEqual(0, finder.Finder.Offset);
        Assert.AreEqual("1", finder.Accepted);
    }

    [TestMethod]
    [DataRow("right", "", "d:31:5 g:21:5 u:21:5", "0,20,40,14", DisplayName = "right")]
    [DataRow("right", "--list-border", "d:31:5 g:21:5 u:21:5 d:20:5 g:40:5", "0,40,20,14", DisplayName = "right, then by the list's border")]
    [DataRow("right", "--list-border", "d:31:5 g:60:5", "0,55,5,14", DisplayName = "right, no narrower than one column")]
    [DataRow("left", "--list-border", "d:30:5 g:20:5", "0,0,20,14", DisplayName = "left")]
    [DataRow("left", "--list-border", "d:31:5 g:21:5", "0,0,20,14", DisplayName = "left by the list's border")]
    [DataRow("up", "--list-border", "d:20:7 g:20:5", "0,0,60,5", DisplayName = "up")]
    [DataRow("up", "--list-border", "d:20:7 g:20:5 u:20:5 d:20:6 g:20:8", "0,0,60,7", DisplayName = "up by the list's border")]
    [DataRow("down", "--list-border", "d:20:8 g:20:6", "5,0,60,9", DisplayName = "down")]
    [DataRow("down", "--list-border", "d:20:8 g:20:6 u:20:6 d:20:5 g:20:8", "8,0,60,6", DisplayName = "down by the list's border")]
    [DataRow("next,4", "--list-border --header-border --header foo", "d:20:7 g:20:8", "7,0,60,5", DisplayName = "next")]
    [DataRow("next,4", "--list-border --header-border --header foo", "d:20:3 g:20:4", "7,0,60,5", DisplayName = "next by the list's border, over the header")]
    [DataRow("next,4", "--list-border --header-border --header foo --layout reverse", "d:20:8 g:20:7", "2,0,60,5", DisplayName = "next in the reverse layout")]
    [DataRow("next,4", "--list-border --header-border --header foo --layout reverse", "d:20:12 g:20:11", "2,0,60,5", DisplayName = "next in the reverse layout by the list's border")]
    public async Task HandleAsync_DragOfTheBorderBetweenPreviewAndList_ResizesThePreview(string window, string options, string script, string expected)
    {
        MouseHarness finder = Finder(window, options.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        await finder.PlayAsync(script);

        Render.Borders.FzfRectangle preview = finder.Finder.Layout.Preview!.Window;
        Assert.AreEqual(expected, $"{preview.Top},{preview.Left},{preview.Width},{preview.Height}");
        Assert.AreEqual("1", finder.Accepted);
    }

    [TestMethod]
    [DataRow("right", "", "d:31:5 u:31:5", DisplayName = "a click on the border")]
    [DataRow("right", "", "d:60:5 g:50:5", DisplayName = "the border's far side")]
    [DataRow("up", "", "d:20:8 g:20:5", DisplayName = "a list without a border")]
    [DataRow("up", "--list-border", "d:20:9 g:20:5", DisplayName = "inside the list")]
    [DataRow("down", "", "d:20:7 g:20:5", DisplayName = "a list without a border, preview below")]
    [DataRow("left", "", "d:31:9 g:21:9", DisplayName = "a list without a border, preview left")]
    [DataRow("right", "--margin 1", "d:1:1 g:5:5", DisplayName = "outside both")]
    public async Task HandleAsync_PressElsewhere_DoesNotResizeThePreview(string window, string options, string script)
    {
        MouseHarness finder = Finder(window, options.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        await finder.PlayAsync(script);

        Assert.IsEmpty(finder.Finder.Sizes);
    }

    [TestMethod]
    public async Task HandleAsync_PreviewHiddenDuringADrag_EndsTheDrag()
    {
        MouseHarness finder = Finder(string.Empty);
        await finder.PlayAsync("d:45:8");
        FzfLayoutSettings shown = finder.Finder.LayoutSettings;
        finder.Finder.LayoutSettings = shown with { Preview = shown.Preview with { Hidden = true } };
        await finder.PlayAsync("g:45:7");
        finder.Finder.LayoutSettings = shown;

        await finder.PlayAsync("g:45:2");

        Assert.AreEqual(0, finder.Finder.Offset);
    }

    private static MouseHarness Finder(string window, params string[] options) =>
        new(Screen, 5, string.Empty, ["--preview", "seq 100", "--preview-window", window.Length == 0 ? "right" : window, .. options]);
}
