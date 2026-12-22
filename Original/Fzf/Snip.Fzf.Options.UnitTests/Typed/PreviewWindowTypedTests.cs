using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfPreviewWindowSpec.From"/> rebuilds fzf 0.76.0's preview window layout, translating
/// <c>parsePreviewWindowImpl</c>, <c>defaultPreviewOpts</c>, <c>--preview-border</c> and <c>applyPreset</c> in
/// <c>src/options.go</c>, and reads the scroll expression as <c>evaluateScrollOffset</c> in <c>src/terminal.go</c>
/// does. BL-389 measured that each <c>--preview-window</c> layers onto the layout so far and <c>default</c> resets
/// it. Measured on the pinned fzf 0.76.0 (<c>fzf -f x OPTION</c>): <c>down,~2,+{2}+3/3,wrap,cycle,hidden</c>,
/// <c>&lt;50(up,3)</c> and <c>+99999999999999999999/99999999999999999999</c> are accepted; <c>100%</c> gives
/// <c>window size too large (max: 99%)</c>, <c>sideways</c> <c>invalid preview window option: sideways</c>, and a
/// threshold or header count past Go's <c>int</c> <c>not a valid integer: N</c>, each exit 2.
/// </summary>
[TestClass]
public sealed class PreviewWindowTypedTests
{
    private const FzfBorderStyle Platform = FzfBorderStyles.UnixDefault;

    private static FzfOptions OptionsOf(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, _ => null, path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static FzfPreviewWindowSpec SpecOf(params string[] arguments) => FzfPreviewWindowSpec.From(OptionsOf(arguments), Platform);

    private static FzfPreviewWindowSpec Window(string layout) => SpecOf("--preview-window=" + layout);

    private static string? ErrorOf(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false).ErrorMessage;

    [TestMethod]
    public void From_NoPreviewOption_IsFzfsDefault()
    {
        FzfPreviewWindowSpec spec = SpecOf("--prompt=>");

        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform), spec);
        Assert.AreEqual(FzfPreviewPosition.Right, spec.Position);
        Assert.AreEqual(FzfSize.Percent(50), spec.Size);
        Assert.AreEqual(FzfBorderStyle.Rounded, spec.Border);
        Assert.IsTrue(spec.Info);
        Assert.IsFalse(spec.Hidden);
        Assert.IsNull(spec.Scroll);
        Assert.IsNull(spec.Alternative);
    }

    [TestMethod]
    public void From_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPreviewWindowSpec.From(null!, Platform));
    }

    [TestMethod]
    public void From_WindowsPlatform_GivesTheSharpBorderByDefault()
    {
        Assert.AreEqual(FzfBorderStyle.Sharp, FzfPreviewWindowSpec.From(OptionsOf(), FzfBorderStyles.WindowsDefault).Border);
    }

    [TestMethod]
    public void From_RightFiftyPercent_GivesThePositionAndPercentage()
    {
        FzfPreviewWindowSpec spec = Window("right,50%");

        Assert.AreEqual(FzfPreviewPosition.Right, spec.Position);
        Assert.AreEqual(FzfSize.Percent(50), spec.Size);
    }

    [TestMethod]
    public void From_UpThreeBorderBottom_GivesFixedLinesAndTheBottomBorder()
    {
        FzfPreviewWindowSpec spec = Window("up,3,border-bottom");

        Assert.AreEqual(Window("up") with { Size = FzfSize.Fixed(3), Border = FzfBorderStyle.Bottom }, spec);
    }

    [TestMethod]
    public void From_DownWithHeaderScrollAndFlags_GivesEveryPart()
    {
        FzfPreviewWindowSpec spec = Window("down,~2,+{2}+3/3,wrap,cycle,hidden");

        Assert.AreEqual(FzfPreviewPosition.Down, spec.Position);
        Assert.AreEqual(2L, spec.HeaderLines);
        Assert.IsTrue(spec.Wrap);
        Assert.IsFalse(spec.WrapWord);
        Assert.IsTrue(spec.Cycle);
        Assert.IsTrue(spec.Hidden);
        Assert.AreEqual("+{2}+3/3", spec.Scroll!.Expression);
        Assert.AreEqual("2", spec.Scroll.Field);
        CollectionAssert.AreEqual(new[] { 3L }, spec.Scroll.Offsets.ToArray());
        Assert.AreEqual(3L, spec.Scroll.Denominator);
    }

    [TestMethod]
    public void From_ScrollWithNegativeFieldManyOffsetsAndNegativeDenominator_ReadsEachPart()
    {
        FzfPreviewScroll scroll = Window("+{-1}+10-2-/2").Scroll!;

        Assert.AreEqual("-1", scroll.Field);
        CollectionAssert.AreEqual(new[] { 10L, -2L }, scroll.Offsets.ToArray());
        Assert.AreEqual(2L, scroll.Denominator);
    }

    [TestMethod]
    public void From_ScrollOfOffsetsOnly_HasNoFieldOrDenominator()
    {
        FzfPreviewScroll scroll = Window("+{n}").Scroll!;
        FzfPreviewScroll offsetsOnly = Window("-5").Scroll!;

        Assert.AreEqual("n", scroll.Field);
        Assert.IsNull(offsetsOnly.Field);
        CollectionAssert.AreEqual(new[] { -5L }, offsetsOnly.Offsets.ToArray());
        Assert.AreEqual(0L, offsetsOnly.Denominator);
    }

    [TestMethod]
    public void From_ScrollNumbersPastGosInt_ReadAsZero()
    {
        FzfPreviewScroll scroll = Window("+99999999999999999999/99999999999999999999").Scroll!;

        CollectionAssert.AreEqual(new[] { 0L }, scroll.Offsets.ToArray());
        Assert.AreEqual(0L, scroll.Denominator);
    }

    [TestMethod]
    public void From_DefaultKeyword_ResetsEverythingBeforeIt()
    {
        FzfPreviewWindowSpec spec = Window("up,10%,wrap,hidden,border-double,~3,+5,default,cycle");

        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform) with { Cycle = true }, spec);
    }

    [TestMethod]
    public void From_TwoOccurrences_LayerTheSecondOntoTheFirst()
    {
        FzfPreviewWindowSpec spec = SpecOf("--preview-window=up,30%,wrap", "--preview-window=hidden,border-sharp");

        Assert.AreEqual(
            FzfPreviewWindowSpec.Default(Platform) with { Position = FzfPreviewPosition.Up, Size = FzfSize.Percent(30), Wrap = true, Hidden = true, Border = FzfBorderStyle.Sharp },
            spec);
    }

    [TestMethod]
    public void From_SecondOccurrenceWithDefault_DropsTheFirst()
    {
        FzfPreviewWindowSpec spec = SpecOf("--preview-window=up,30%,wrap", "--preview-window=default,left");

        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform) with { Position = FzfPreviewPosition.Left }, spec);
    }

    [TestMethod]
    public void From_Alternative_StartsFromTheLayoutShownAndKeepsTheThreshold()
    {
        FzfPreviewWindowSpec spec = Window("right,hidden,wrap,<50(up,3,default,down)");

        Assert.AreEqual(50L, spec.Threshold);
        Assert.IsTrue(spec.Hidden);
        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform) with { Position = FzfPreviewPosition.Down }, spec.Alternative);
    }

    [TestMethod]
    public void From_AlternativeWithoutDefault_InheritsTheLayoutButNotHidden()
    {
        FzfPreviewWindowSpec spec = Window("left,40%,hidden,<80(up)");

        Assert.AreEqual(spec with { Position = FzfPreviewPosition.Up, Hidden = false, Alternative = null }, spec.Alternative);
    }

    [TestMethod]
    public void From_LaterOccurrenceWithoutAlternative_KeepsTheEarlierAlternative()
    {
        FzfPreviewWindowSpec spec = SpecOf("--preview-window=<80(up)", "--preview-window=left");

        Assert.AreEqual(80L, spec.Threshold);
        Assert.AreEqual(FzfPreviewPosition.Up, spec.Alternative!.Position);
    }

    [TestMethod]
    [DataRow("up", FzfPreviewPosition.Up)]
    [DataRow("top", FzfPreviewPosition.Up)]
    [DataRow("down", FzfPreviewPosition.Down)]
    [DataRow("bottom", FzfPreviewPosition.Down)]
    [DataRow("left", FzfPreviewPosition.Left)]
    [DataRow("right", FzfPreviewPosition.Right)]
    [DataRow("next", FzfPreviewPosition.Next)]
    public void From_PositionWord_GivesItsPosition(string word, FzfPreviewPosition position)
    {
        Assert.AreEqual(position, Window("up," + word).Position);
    }

    [TestMethod]
    [DataRow("rounded", FzfBorderStyle.Rounded)]
    [DataRow("border", FzfBorderStyle.Rounded)]
    [DataRow("border-rounded", FzfBorderStyle.Rounded)]
    [DataRow("border-line", FzfBorderStyle.Line)]
    [DataRow("sharp", FzfBorderStyle.Sharp)]
    [DataRow("border-sharp", FzfBorderStyle.Sharp)]
    [DataRow("border-bold", FzfBorderStyle.Bold)]
    [DataRow("border-block", FzfBorderStyle.Block)]
    [DataRow("border-thinblock", FzfBorderStyle.ThinBlock)]
    [DataRow("border-double", FzfBorderStyle.Double)]
    [DataRow("border-dashed", FzfBorderStyle.Dashed)]
    [DataRow("noborder", FzfBorderStyle.None)]
    [DataRow("border-none", FzfBorderStyle.None)]
    [DataRow("border-horizontal", FzfBorderStyle.Horizontal)]
    [DataRow("border-vertical", FzfBorderStyle.Vertical)]
    [DataRow("border-up", FzfBorderStyle.Top)]
    [DataRow("border-top", FzfBorderStyle.Top)]
    [DataRow("border-down", FzfBorderStyle.Bottom)]
    [DataRow("border-bottom", FzfBorderStyle.Bottom)]
    [DataRow("border-left", FzfBorderStyle.Left)]
    [DataRow("border-right", FzfBorderStyle.Right)]
    public void From_BorderWord_GivesItsStyle(string word, FzfBorderStyle border)
    {
        Assert.AreEqual(border, Window("border-sharp," + word).Border);
    }

    [TestMethod]
    public void From_OnAndOffWords_TheLaterWins()
    {
        FzfPreviewWindowSpec on = Window("nohidden,hidden,nocycle,cycle,nofollow,follow,noinfo,info,nowrap,wrap-word");
        FzfPreviewWindowSpec off = Window("hidden,nohidden,cycle,nocycle,follow,nofollow,info,noinfo,wrap-word,nowrap");

        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform) with { Hidden = true, Cycle = true, Follow = true, Info = true, Wrap = true, WrapWord = true }, on);
        Assert.AreEqual(FzfPreviewWindowSpec.Default(Platform) with { Info = false }, off);
    }

    [TestMethod]
    public void From_PreviewBorder_SetsTheBorderInOrderWithTheLayout()
    {
        Assert.AreEqual(FzfBorderStyle.Double, SpecOf("--preview-window=border-sharp", "--preview-border=double").Border);
        Assert.AreEqual(FzfBorderStyle.Sharp, SpecOf("--preview-border=double", "--preview-window=border-sharp").Border);
    }

    [TestMethod]
    public void From_PreviewBorderWithoutStyle_TakesTheDefaultStyle()
    {
        Assert.AreEqual(Platform, SpecOf("--preview-window=border-double", "--preview-border").Border);
    }

    [TestMethod]
    public void From_NoPreviewBorder_HasNoBorder()
    {
        Assert.AreEqual(FzfBorderStyle.None, SpecOf("--no-preview-border").Border);
    }

    [TestMethod]
    public void From_MinimalStyle_DrawsALineWithoutTheScrollPosition()
    {
        FzfPreviewWindowSpec spec = SpecOf("--style=minimal");

        Assert.AreEqual(FzfBorderStyle.Line, spec.Border);
        Assert.IsFalse(spec.Info);
    }

    [TestMethod]
    public void From_DefaultStyleAfterMinimal_RestoresThePlatformBorderAndScrollPosition()
    {
        FzfPreviewWindowSpec spec = SpecOf("--style=minimal", "--style=DEFAULT");

        Assert.AreEqual(Platform, spec.Border);
        Assert.IsTrue(spec.Info);
    }

    [TestMethod]
    public void From_FullStyleWithBorder_MakesThatTheDefaultForTheDefaultKeyword()
    {
        FzfPreviewWindowSpec styled = SpecOf("--preview-window=noinfo", "--style=full:double");
        FzfPreviewWindowSpec reset = SpecOf("--style=full:double", "--preview-window=border-sharp,default");

        Assert.AreEqual(FzfBorderStyle.Double, styled.Border);
        Assert.IsTrue(styled.Info);
        Assert.AreEqual(FzfBorderStyle.Double, reset.Border);
        Assert.AreEqual(FzfBorderStyle.Double, SpecOf("--style=full:double", "--preview-border").Border);
    }

    [TestMethod]
    public void From_FullStyleWithoutBorder_TakesThePlatformBorder()
    {
        Assert.AreEqual(Platform, SpecOf("--preview-window=border-double", "--style=full").Border);
    }

    [TestMethod]
    [DataRow("window size too large (max: 99%)", "--preview-window=100%")]
    [DataRow("invalid preview window option: sideways", "--preview-window=sideways")]
    [DataRow("not a valid integer: 99999999999999999999", "--preview-window=<99999999999999999999(up)")]
    [DataRow("not a valid integer: 99999999999999999999", "--preview-window=~99999999999999999999")]
    public void Parse_BadPreviewWindow_FailsWithFzfsMessage(string message, string argument)
    {
        Assert.AreEqual(message, ErrorOf("-f", "x", argument));
    }

    [TestMethod]
    [DataRow("--style=full:double", FzfBorderStyle.Double)]
    [DataRow("--style=minimal", Platform)]
    [DataRow("--preview-border=sharp", Platform)]
    public void DefaultBorderFrom_StyleOption_GivesTheStyleDefaultResetsTo(string option, FzfBorderStyle expected)
    {
        Assert.AreEqual(expected, FzfPreviewWindowSpec.DefaultBorderFrom(OptionsOf(option), Platform));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfPreviewWindowSpec.DefaultBorderFrom(null!, Platform));
    }

    [TestMethod]
    public void Apply_Layout_ChangesOnlyWhatItNames()
    {
        FzfPreviewWindowSpec start = Window("up,40%,wrap,<50(left)");

        FzfPreviewWindowSpec changed = start.Apply("down", Platform);

        Assert.AreEqual(start with { Position = FzfPreviewPosition.Down }, changed);
        Assert.AreSame(start.Alternative, changed.Alternative);
        Assert.AreEqual(FzfPreviewWindowSpec.Default(FzfBorderStyle.Double), start.Apply("default", FzfBorderStyle.Double));
        Assert.ThrowsExactly<ArgumentNullException>(() => start.Apply(null!, Platform));
    }
}
