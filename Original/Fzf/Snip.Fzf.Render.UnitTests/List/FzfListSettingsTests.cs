using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfListSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesFzfsDefaults()
    {
        FzfListSettings settings = FzfListSettings.From(FzfOptions.Default, _ => null);

        Assert.AreEqual(FzfListSettings.Default, settings);
        Assert.AreEqual("▌", settings.Pointer);
        Assert.AreEqual("┃", settings.Marker);
        Assert.AreEqual("··", settings.Ellipsis);
        Assert.AreEqual(8, settings.Tabstop);
        Assert.AreEqual(10, settings.HorizontalScrollOffset);
        Assert.IsTrue(settings.HorizontalScroll);
        Assert.IsFalse(settings.KeepRight);
        Assert.IsFalse(settings.HighlightLine);
        Assert.IsTrue(settings.Colored);
        Assert.AreEqual(FzfLayout.Default, settings.Layout);
        Assert.AreEqual("▌", settings.PointerBlank);
        Assert.AreEqual(" ", settings.MarkerBlank);
    }

    [TestMethod]
    public void From_ListOptions_ReadsEach()
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf(
            "--pointer=>>", "--marker=*", "--gutter=|", "--ellipsis=~", "--tabstop=4", "--no-hscroll", "--hscroll-off=3",
            "--keep-right", "--highlight-line", "--layout=reverse", "--no-color");

        FzfListSettings settings = FzfListSettings.From(options, _ => null);

        Assert.AreEqual(new FzfListSettings
        {
            Pointer = ">>",
            Marker = "*",
            Gutter = "|",
            Ellipsis = "~",
            Tabstop = 4,
            HorizontalScroll = false,
            HorizontalScrollOffset = 3,
            KeepRight = true,
            HighlightLine = true,
            Layout = FzfLayout.Reverse,
            Colored = false,
        }, settings);
        Assert.AreEqual(2, settings.PointerWidth);
        Assert.AreEqual("| ", settings.PointerBlank);
    }

    [TestMethod]
    public void From_LaterOffSwitches_WinOverEarlierOnes()
    {
        FzfOptions options = FzfStylesMeasured.OptionsOf("--keep-right", "--no-keep-right", "--highlight-line", "--no-highlight-line", "--no-hscroll");
        options = options with { InteractiveOrder = options.InteractiveOrder.Add(KeyValuePair.Create("hscroll", (string?)null)) };

        FzfListSettings settings = FzfListSettings.From(options, _ => null);

        Assert.IsFalse(settings.KeepRight);
        Assert.IsFalse(settings.HighlightLine);
        Assert.IsTrue(settings.HorizontalScroll);
    }

    [TestMethod]
    public void From_NoUnicode_GivesAsciiSignsAndAReversedSpaceGutter()
    {
        FzfListSettings settings = FzfListSettings.From(FzfStylesMeasured.OptionsOf("--no-unicode"), _ => null);

        Assert.AreEqual(">", settings.Pointer);
        Assert.AreEqual(">", settings.Marker);
        Assert.AreEqual(" ", settings.Gutter);
        Assert.IsTrue(settings.IsGutterReversed);
        Assert.AreEqual("..", settings.Ellipsis);
    }

    [TestMethod]
    public void From_NoUnicodeWithGutter_KeepsTheGutterUnreversed()
    {
        FzfListSettings settings = FzfListSettings.From(FzfStylesMeasured.OptionsOf("--no-unicode", "--gutter=:"), _ => null);

        Assert.AreEqual(":", settings.Gutter);
        Assert.IsFalse(settings.IsGutterReversed);
    }

    [TestMethod]
    [DataRow("full", true)]
    [DataRow("full:rounded", true)]
    [DataRow("default", false)]
    [DataRow("minimal", false)]
    public void From_Style_SetsHighlightLineOnlyForFull(string preset, bool highlightLine)
    {
        FzfListSettings settings = FzfListSettings.From(FzfStylesMeasured.OptionsOf("--highlight-line", $"--style={preset}"), _ => null);

        Assert.AreEqual(highlightLine, settings.HighlightLine);
    }

    [TestMethod]
    public void From_MinimalStyle_UsesASpaceGutterUnreversed()
    {
        FzfListSettings settings = FzfListSettings.From(FzfStylesMeasured.OptionsOf("--style=minimal"), _ => null);

        Assert.AreEqual(" ", settings.Gutter);
        Assert.IsFalse(settings.IsGutterReversed);
    }

    [TestMethod]
    public void From_NoColorVariable_TurnsColoursOff()
    {
        FzfListSettings settings = FzfListSettings.From(FzfOptions.Default, name => name == FzfTheme.NoColorVariable ? "1" : null);

        Assert.IsFalse(settings.Colored);
    }

    [TestMethod]
    [DataRow("\u200b", "\u200b ", 1)]
    [DataRow("", "", 0)]
    public void From_MarkerOfNoWidth_IsPaddedOnlyWhenNotEmpty(string marker, string expected, int width)
    {
        FzfOptions options = FzfOptions.Default with { InteractiveSettings = FzfOptions.Default.InteractiveSettings.SetItem("marker", marker) };

        FzfListSettings settings = FzfListSettings.From(options, _ => null);

        Assert.AreEqual(expected, settings.Marker);
        Assert.AreEqual(width, settings.MarkerWidth);
    }

    [TestMethod]
    public void PointerBlank_EmptyPointer_IsEmpty()
    {
        FzfListSettings settings = FzfListSettings.Default with { Pointer = string.Empty };

        Assert.AreEqual(string.Empty, settings.PointerBlank);
    }

    [TestMethod]
    public void From_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfListSettings.From(null!, _ => null));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfListSettings.From(FzfOptions.Default, null!));
    }
}
