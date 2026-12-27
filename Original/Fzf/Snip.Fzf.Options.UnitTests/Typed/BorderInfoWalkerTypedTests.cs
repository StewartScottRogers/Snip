using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Options.Typed.Walker;
using B = Snip.Fzf.Options.Typed.Border.FzfBorderStyle;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfBorderStyles.From"/>, <see cref="FzfInfoStyle.From"/> and <see cref="FzfWalkerSettings.From"/>
/// rebuild fzf 0.76.0's border shapes, match counter style and walker options, translating <c>parseBorder</c>,
/// <c>applyPreset</c>, <c>parseInfoStyle</c> and <c>parseWalkerOpts</c> in <c>src/options.go</c>. The bad values
/// are pinned against the pinned fzf by <c>FzfInteractiveValueTests</c>.
/// </summary>
[TestClass]
public sealed class BorderInfoWalkerTypedTests
{
    private static FzfOptions OptionsOf(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, _ => null, path => throw new AssertFailedException(path), path => path is "src" or "docs");
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static FzfBorderStyles BordersOf(params string[] arguments) => FzfBorderStyles.From(OptionsOf(arguments), FzfBorderStyles.WindowsDefault);

    [TestMethod]
    public void From_NoBorderOption_LeavesEverySectionUndefined()
    {
        FzfBorderStyles styles = FzfBorderStyles.From(OptionsOf("--prompt=>"), FzfBorderStyles.UnixDefault);

        Assert.AreEqual(new FzfBorderStyles(B.Rounded, B.Undefined, B.Undefined, B.Undefined, B.Undefined, B.Undefined, B.Undefined), styles);
    }

    [TestMethod]
    [DataRow("rounded", B.Rounded)]
    [DataRow("sharp", B.Sharp)]
    [DataRow("bold", B.Bold)]
    [DataRow("block", B.Block)]
    [DataRow("thinblock", B.ThinBlock)]
    [DataRow("double", B.Double)]
    [DataRow("dashed", B.Dashed)]
    [DataRow("horizontal", B.Horizontal)]
    [DataRow("vertical", B.Vertical)]
    [DataRow("top", B.Top)]
    [DataRow("bottom", B.Bottom)]
    [DataRow("left", B.Left)]
    [DataRow("right", B.Right)]
    [DataRow("line", B.Line)]
    [DataRow("none", B.None)]
    public void From_BorderName_IsItsStyle(string name, B style)
    {
        FzfBorderStyles styles = BordersOf($"--border={name}", "--input-border", name, $"--header-border={name}", $"--header-lines-border={name}", $"--footer-border={name}");

        Assert.AreEqual(style, styles.Border);
        Assert.AreEqual(style, styles.Input);
        Assert.AreEqual(style, styles.Header);
        Assert.AreEqual(style, styles.HeaderLines);
        Assert.AreEqual(style, styles.Footer);
        Assert.AreEqual(B.Undefined, styles.List);
    }

    [TestMethod]
    public void From_InlineBorderName_IsTheInlineStyleOfHeaderAndFooterSections()
    {
        // fzf allows inline for these three sections only.
        FzfBorderStyles styles = BordersOf("--header-border=inline", "--header-lines-border", "inline", "--footer-border=inline");

        Assert.AreEqual(B.Inline, styles.Header);
        Assert.AreEqual(B.Inline, styles.HeaderLines);
        Assert.AreEqual(B.Inline, styles.Footer);
    }

    [TestMethod]
    [DataRow("rounded", B.Rounded)]
    [DataRow("double", B.Double)]
    [DataRow("none", B.None)]
    public void From_ListBorderName_IsItsStyle(string name, B style)
    {
        Assert.AreEqual(style, BordersOf($"--list-border={name}").List);
    }

    [TestMethod]
    [DataRow(B.Sharp)]
    [DataRow(B.Rounded)]
    public void From_BorderWithoutStyle_TakesThePlatformDefault(B platformDefault)
    {
        FzfBorderStyles styles = FzfBorderStyles.From(
            OptionsOf("--border", "--list-border", "--input-border", "--header-border", "--header-lines-border", "--footer-border"), platformDefault);

        Assert.AreEqual(new FzfBorderStyles(platformDefault, platformDefault, platformDefault, platformDefault, platformDefault, platformDefault, platformDefault), styles);
    }

    [TestMethod]
    public void From_NoForms_ClearEachSection()
    {
        FzfBorderStyles styles = BordersOf(
            "--border", "--list-border", "--input-border", "--header-border", "--header-lines-border", "--footer-border",
            "--no-border", "--no-list-border", "--no-input-border", "--no-header-border", "--no-header-lines-border", "--no-footer-border");

        Assert.AreEqual(new FzfBorderStyles(B.Sharp, B.None, B.None, B.None, B.None, B.Undefined, B.None), styles);
    }

    [TestMethod]
    public void From_BorderAfterItsNoForm_SetsItAgain()
    {
        Assert.AreEqual(B.Bold, BordersOf("--no-border", "--border=bold").Border);
    }

    [TestMethod]
    [DataRow("default")]
    [DataRow("DEFAULT")]
    public void From_DefaultStyle_UnsetsTheSectionsButNotTheBorder(string preset)
    {
        FzfBorderStyles styles = BordersOf("--border=bold", "--list-border=double", "--input-border", "--header-border", "--footer-border", "--header-lines-border=top", $"--style={preset}");

        Assert.AreEqual(new FzfBorderStyles(B.Sharp, B.Bold, B.Undefined, B.Undefined, B.Undefined, B.Top, B.Undefined), styles);
    }

    [TestMethod]
    public void From_MinimalStyle_GivesTheFooterALine()
    {
        FzfBorderStyles styles = BordersOf("--list-border=double", "--style=Minimal");

        Assert.AreEqual(new FzfBorderStyles(B.Sharp, B.Undefined, B.Undefined, B.Undefined, B.Undefined, B.Undefined, B.Line), styles);
    }

    [TestMethod]
    [DataRow("full", B.Sharp)]
    [DataRow("full:", B.Sharp)]
    [DataRow("full:double", B.Double)]
    [DataRow("full:none", B.None)]
    public void From_FullStyle_GivesEverySectionItsStyle(string preset, B style)
    {
        FzfBorderStyles styles = BordersOf("--border=bold", $"--style={preset}");

        Assert.AreEqual(new FzfBorderStyles(style, B.Bold, style, style, style, B.Undefined, style), styles);
    }

    [TestMethod]
    public void From_FullLineStyle_SetsTheBorderAndLeavesTheListToItsOption()
    {
        FzfBorderStyles styles = BordersOf("--list-border=double", "--style=full:line");
        FzfBorderStyles listAfter = BordersOf("--style=full:line", "--list-border", "--border");

        Assert.AreEqual(new FzfBorderStyles(B.Line, B.Line, B.Double, B.Line, B.Line, B.Undefined, B.Line), styles);
        Assert.AreEqual(B.Rounded, listAfter.List);
        Assert.AreEqual(B.Line, listAfter.Border);
    }

    [TestMethod]
    public void From_StyleAfterFullStyle_ResetsTheDefaultToThePlatforms()
    {
        FzfBorderStyles styles = BordersOf("--style=full:double", "--style=default", "--border");

        Assert.AreEqual(B.Sharp, styles.Default);
        Assert.AreEqual(B.Sharp, styles.Border);
    }

    [TestMethod]
    public void From_NoInfoOption_IsTheDefaultWithoutPrefix()
    {
        Assert.AreEqual(FzfInfoStyle.Default, FzfInfoStyle.From(OptionsOf("--prompt=>")));
        Assert.AreEqual(new FzfInfoStyle(FzfInfoPlacement.Default, string.Empty), FzfInfoStyle.Default);
    }

    [TestMethod]
    [DataRow("default", FzfInfoPlacement.Default, "")]
    [DataRow("right", FzfInfoPlacement.Right, "")]
    [DataRow("inline", FzfInfoPlacement.Inline, " < ")]
    [DataRow("inline-right", FzfInfoPlacement.InlineRight, "")]
    [DataRow("hidden", FzfInfoPlacement.Hidden, "")]
    [DataRow("inline:> ", FzfInfoPlacement.Inline, "> ")]
    [DataRow("inline:", FzfInfoPlacement.Inline, "")]
    [DataRow("inline:a\nb", FzfInfoPlacement.Inline, "a b")]
    [DataRow("inline-right:[", FzfInfoPlacement.InlineRight, "[")]
    [DataRow("inline-right:x:y", FzfInfoPlacement.InlineRight, "x:y")]
    public void From_Info_IsItsPlacementAndPrefix(string value, FzfInfoPlacement placement, string prefix)
    {
        FzfInfoStyle style = FzfInfoStyle.From(OptionsOf("--info=inline:old", "--info", value));

        Assert.AreEqual(new FzfInfoStyle(placement, prefix), style);
    }

    [TestMethod]
    public void From_InlineInfo_IsInlineWithTheDefaultPrefix()
    {
        Assert.AreEqual(new FzfInfoStyle(FzfInfoPlacement.Inline, FzfInfoStyle.DefaultInlinePrefix), FzfInfoStyle.From(OptionsOf("--info=right", "--inline-info")));
    }

    [TestMethod]
    [DataRow("--no-inline-info", FzfInfoPlacement.Default)]
    [DataRow("--no-info", FzfInfoPlacement.Hidden)]
    [DataRow("--style=minimal", FzfInfoPlacement.Default)]
    [DataRow("--style=Default", FzfInfoPlacement.Default)]
    [DataRow("--style=full", FzfInfoPlacement.InlineRight)]
    [DataRow("--style=full:bold", FzfInfoPlacement.InlineRight)]
    public void From_PlacementOptions_KeepThePrefix(string option, FzfInfoPlacement placement)
    {
        Assert.AreEqual(new FzfInfoStyle(placement, "> "), FzfInfoStyle.From(OptionsOf("--info=inline:> ", option)));
    }

    [TestMethod]
    public void From_InfoAfterNoInfo_ShowsItAgain()
    {
        Assert.AreEqual(FzfInfoPlacement.Right, FzfInfoStyle.From(OptionsOf("--no-info", "--info=right")).Placement);
    }

    [TestMethod]
    public void From_NoWalkerOption_IsFzfsDefault()
    {
        FzfWalkerSettings settings = FzfWalkerSettings.From(OptionsOf("--prompt=>"));

        Assert.AreSame(FzfWalkerSettings.Default, settings);
        Assert.IsTrue(settings.Files);
        Assert.IsFalse(settings.Directories);
        Assert.IsTrue(settings.Follow);
        Assert.IsTrue(settings.Hidden);
        CollectionAssert.AreEqual(new[] { "." }, settings.Roots.ToArray());
        CollectionAssert.AreEqual(new[] { ".git", "node_modules" }, settings.Skip.ToArray());
    }

    [TestMethod]
    [DataRow("file,dir,follow,hidden", true, true, true, true)]
    [DataRow("FILE,,Dir", true, true, false, false)]
    [DataRow("dir", false, true, false, false)]
    [DataRow("file,hidden", true, false, false, true)]
    [DataRow("dir,follow", false, true, true, false)]
    public void From_Walker_IsItsFlags(string value, bool files, bool directories, bool follow, bool hidden)
    {
        FzfWalkerSettings settings = FzfWalkerSettings.From(OptionsOf("--walker=dir", "--walker", value));

        Assert.AreEqual(files, settings.Files);
        Assert.AreEqual(directories, settings.Directories);
        Assert.AreEqual(follow, settings.Follow);
        Assert.AreEqual(hidden, settings.Hidden);
        CollectionAssert.AreEqual(new[] { "." }, settings.Roots.ToArray());
    }

    [TestMethod]
    [DataRow("target", new[] { "target" })]
    [DataRow("a,,b,", new[] { "a", "b" })]
    [DataRow(",", new string[0])]
    public void From_WalkerSkip_IsItsNonEmptyNamesAndTheLastWins(string value, string[] expected)
    {
        FzfWalkerSettings settings = FzfWalkerSettings.From(OptionsOf("--walker-skip=.git", "--walker-skip", value));

        CollectionAssert.AreEqual(expected, settings.Skip.ToArray());
        Assert.IsTrue(settings.Files);
    }

    [TestMethod]
    public void From_WalkerRoot_IsItsDirectoriesAndTheLastWins()
    {
        FzfWalkerSettings settings = FzfWalkerSettings.From(OptionsOf("--walker-root", "docs", "--walker-root", "src", "docs", "--walker=dir"));

        CollectionAssert.AreEqual(new[] { "src", "docs" }, settings.Roots.ToArray());
        Assert.IsTrue(settings.Directories);
        CollectionAssert.AreEqual(new[] { ".git", "node_modules" }, settings.Skip.ToArray());
    }
}
