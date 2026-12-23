using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;
using static Snip.Fzf.Render.Layout.FzfLayoutText;

namespace Snip.Fzf.Render.Layout;

[TestClass]
public sealed class FzfLayoutSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesFzfDefaults()
    {
        FzfLayoutSettings settings = SettingsOf(string.Empty);

        Assert.AreEqual(FzfLayout.Default, settings.Layout);
        Assert.AreEqual(FzfInfoPlacement.Default, settings.Info);
        Assert.IsNull(settings.Height);
        Assert.IsTrue(settings.IsFullscreen);
        Assert.IsTrue(settings.HasScrollbar);
        Assert.IsTrue(settings.HeaderVisible);
        Assert.IsFalse(settings.HasPreviewCommand);
        Assert.IsFalse(settings.Inputless);
        Assert.IsFalse(settings.HeaderFirst);
        Assert.IsNull(settings.Separator);
        Assert.AreEqual(0, settings.HeaderTextLines + settings.HeaderLines + settings.FooterLines);
        Assert.AreEqual(FzfPreviewPosition.Right, settings.Preview.Position);
        Assert.AreEqual(FzfBorderStyle.Undefined, settings.Borders.List);
    }

    [TestMethod]
    public void Default_IsTheSettingsOfNoOptions()
    {
        Assert.AreEqual(FzfLayoutSettings.Default, SettingsOf(string.Empty));
    }

    [TestMethod]
    [DataRow("--header=A", 1)]
    [DataRow("--header=A\nB", 2)]
    [DataRow("--header=A\nB\n", 2)]
    [DataRow("--header=A\n\n", 2)]
    [DataRow("--header=A --no-header", 0)]
    public void From_Header_CountsItsLinesAsFzf(string option, int lines)
    {
        Assert.AreEqual(lines, SettingsOf(option).HeaderTextLines);
    }

    [TestMethod]
    [DataRow("--footer=A\nB", 2)]
    [DataRow("--footer=A --no-footer", 0)]
    public void From_Footer_CountsItsLines(string option, int lines)
    {
        Assert.AreEqual(lines, SettingsOf(option).FooterLines);
    }

    [TestMethod]
    [DataRow("--header-first", true)]
    [DataRow("--header-first --no-header-first", false)]
    public void From_HeaderFirst_TakesTheLastOption(string options, bool headerFirst)
    {
        Assert.AreEqual(headerFirst, SettingsOf(options).HeaderFirst);
    }

    [TestMethod]
    [DataRow("--scrollbar=x", true)]
    [DataRow("--no-scrollbar", false)]
    [DataRow("--no-scrollbar --scrollbar", true)]
    public void From_Scrollbar_SaysWhetherOneIsShown(string options, bool shown)
    {
        Assert.AreEqual(shown, SettingsOf(options).HasScrollbar);
    }

    [TestMethod]
    [DataRow("--style=minimal", "")]
    [DataRow("--style=MINIMAL", "")]
    [DataRow("--style=default", null)]
    [DataRow("--style=full", null)]
    [DataRow("--style=full:line", null)]
    [DataRow("--separator=ab --style=minimal", "")]
    [DataRow("--separator=ab --style=default", null)]
    [DataRow("--no-separator --style=full:double", null)]
    [DataRow("--style=minimal --separator=ab", "ab")]
    [DataRow("--style=default --no-separator", "")]
    [DataRow("--style=full --separator=ab", "ab")]
    [DataRow("--style=minimal --style=full", null)]
    [DataRow("--style=full --style=minimal", "")]
    [DataRow("--style=minimal --info=inline-right", "")]
    [DataRow("--style=minimal --scrollbar=x", "")]
    public void From_StyleAndSeparator_AppliesThemInOrder(string options, string? separator)
    {
        Assert.AreEqual(separator, SettingsOf(options).Separator);
    }

    [TestMethod]
    [DataRow("--style=minimal", "")]
    [DataRow("--style=default", null)]
    [DataRow("--style=full", null)]
    [DataRow("--style=full:line", null)]
    [DataRow("--scrollbar=xy --style=minimal", "")]
    [DataRow("--scrollbar=xy --style=default", null)]
    [DataRow("--no-scrollbar --style=full:double", null)]
    [DataRow("--style=minimal --scrollbar=xy", "xy")]
    [DataRow("--style=minimal --scrollbar", null)]
    [DataRow("--style=default --no-scrollbar", "")]
    [DataRow("--style=full --scrollbar=xy", "xy")]
    [DataRow("--style=minimal --style=default", null)]
    [DataRow("--style=default --style=minimal", "")]
    [DataRow("--style=minimal --separator=ab", "")]
    public void From_StyleAndScrollbar_AppliesThemInOrder(string options, string? scrollbar)
    {
        Assert.AreEqual(scrollbar, SettingsOf(options).Scrollbar);
    }

    [TestMethod]
    [DataRow("--preview=cat", true)]
    [DataRow("--preview=cat --no-preview", false)]
    public void From_Preview_SaysWhetherACommandIsGiven(string options, bool hasCommand)
    {
        Assert.AreEqual(hasCommand, SettingsOf(options).HasPreviewCommand);
    }

    [TestMethod]
    public void From_EmptyPreviewCommand_HasNoCommand()
    {
        Assert.IsFalse(FzfLayoutSettings.From(Theme.FzfStylesMeasured.OptionsOf("--preview", string.Empty), FzfBorderStyles.UnixDefault).HasPreviewCommand);
    }

    [TestMethod]
    [DataRow("--separator=ab", "ab")]
    [DataRow("--no-separator", "")]
    public void From_Separator_KeepsItsText(string option, string separator)
    {
        Assert.AreEqual(separator, SettingsOf(option).Separator);
    }

    [TestMethod]
    public void From_SizesInputAndInfo_TakesTheTypedOptions()
    {
        FzfLayoutSettings settings = SettingsOf("--no-input --layout=reverse --info=inline --margin=1 --padding=2 --height=~40% --min-height=5 --header-lines=3 --border --preview-window=up");

        Assert.IsTrue(settings.Inputless);
        Assert.AreEqual(FzfLayout.Reverse, settings.Layout);
        Assert.AreEqual(FzfInfoPlacement.Inline, settings.Info);
        Assert.AreEqual(FzfSize.Fixed(1), settings.Margin.Top);
        Assert.AreEqual(FzfSize.Fixed(2), settings.Padding.Left);
        Assert.AreEqual(new FzfHeight(FzfSize.Percent(40), true, false), settings.Height);
        Assert.AreEqual(new FzfMinimumHeight(5, false), settings.MinimumHeight);
        Assert.AreEqual(3, settings.HeaderLines);
        Assert.AreEqual(FzfBorderStyle.Rounded, settings.Borders.Border);
        Assert.AreEqual(FzfPreviewPosition.Up, settings.Preview.Position);
    }

    [TestMethod]
    [DataRow("--height=50%", false)]
    [DataRow("--height=100%", true)]
    [DataRow("--height=0", true)]
    [DataRow("--height=~100%", false)]
    [DataRow("--height=100", false)]
    public void IsFullscreen_Height_IsFullScreenOnlyForAWholeHeightNotAdaptive(string option, bool fullscreen)
    {
        Assert.AreEqual(fullscreen, SettingsOf(option).IsFullscreen);
    }

    [TestMethod]
    public void From_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfLayoutSettings.From(null!, FzfBorderStyles.UnixDefault));
    }
}
