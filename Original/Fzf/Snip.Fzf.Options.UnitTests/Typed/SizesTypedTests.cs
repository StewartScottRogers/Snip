using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfSizes.From"/> rebuilds fzf 0.76.0's height, minimum height, margin, padding, layout and popup,
/// translating <c>parseHeight</c>, <c>parseSize</c>, <c>parseMargin</c>, <c>parseLayout</c> and
/// <c>parseTmuxOptions</c> in <c>src/options.go</c>, each option applied in the order read. The error texts are
/// measured on the pinned fzf 0.76.0 (<c>fzf -f x OPTION</c>, exit 2): <c>--height=150%</c> gives
/// <c>height too large (max: 100%)</c>, <c>--height=~abc</c> and <c>--height=-abc</c> give
/// <c>not a valid integer: abc</c>, <c>--height=--3</c> gives <c>height must be non-negative</c>; <c>--height=-3</c>,
/// <c>--height=~-5.5%</c>, <c>--height=+3</c>, <c>--padding=1,2%</c>, <c>--tmux=left,30%</c> and <c>--popup</c> are accepted.
/// </summary>
[TestClass]
public sealed class SizesTypedTests
{
    private static FzfOptions OptionsOf(string? defaultOptions, params string[] arguments)
    {
        Dictionary<string, string> environment = defaultOptions is null ? [] : new() { [FzfOptionsParser.DefaultOptionsVariable] = defaultOptions };
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, name => environment.GetValueOrDefault(name), path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static FzfSizes SizesOf(params string[] arguments) => FzfSizes.From(OptionsOf(null, arguments));

    private static string? ErrorOf(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false).ErrorMessage;

    private static FzfSize Fixed(double value) => FzfSize.Fixed(value);

    private static FzfSize Percent(double value) => FzfSize.Percent(value);

    [TestMethod]
    public void From_NoSizeOption_GivesFzfsDefaults()
    {
        FzfSizes sizes = SizesOf("--prompt=>");

        Assert.AreEqual(FzfSizes.Default, sizes);
        Assert.IsNull(sizes.Height);
        Assert.AreEqual(new FzfMinimumHeight(10, true), sizes.MinimumHeight);
        Assert.AreEqual(FzfSides.None, sizes.Margin);
        Assert.AreEqual(FzfSides.None, sizes.Padding);
        Assert.AreEqual(FzfLayout.Default, sizes.Layout);
        Assert.IsNull(sizes.Popup);
    }

    [TestMethod]
    public void From_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfSizes.From(null!));
    }

    [TestMethod]
    public void From_PercentHeight_GivesAPercentage()
    {
        Assert.AreEqual(new FzfHeight(Percent(40), false, false), SizesOf("--height=40%").Height);
    }

    [TestMethod]
    public void From_AdaptiveHeight_MarksItAdaptive()
    {
        Assert.AreEqual(new FzfHeight(Fixed(10), true, false), SizesOf("--height=~10").Height);
    }

    [TestMethod]
    public void From_NegativeHeight_CountsFromTheTerminalHeight()
    {
        Assert.AreEqual(new FzfHeight(Fixed(3), false, true), SizesOf("--height=-3").Height);
    }

    [TestMethod]
    public void From_AdaptiveNegativeDecimalPercent_KeepsAllThree()
    {
        Assert.AreEqual(new FzfHeight(Percent(5.5), true, true), SizesOf("--height=~-5.5%").Height);
    }

    [TestMethod]
    public void From_HeightThenNoHeight_IsFullScreen()
    {
        Assert.IsNull(SizesOf("--height=40%", "--no-height").Height);
    }

    [TestMethod]
    public void From_NoHeightThenHeight_KeepsTheHeight()
    {
        Assert.AreEqual(new FzfHeight(Fixed(5), false, false), SizesOf("--no-height", "--height=5").Height);
    }

    [TestMethod]
    [DataRow("5", 5, false)]
    [DataRow("5+", 5, true)]
    [DataRow("0", 0, false)]
    public void From_MinimumHeight_GivesTheLinesAndWhetherSectionsAdd(string value, int lines, bool addsSectionLines)
    {
        Assert.AreEqual(new FzfMinimumHeight(lines, addsSectionLines), SizesOf("--min-height=" + value).MinimumHeight);
    }

    [TestMethod]
    [DataRow("margin")]
    [DataRow("padding")]
    public void From_OneSize_SetsAllFourSides(string option)
    {
        FzfSizes sizes = SizesOf($"--{option}=2");

        Assert.AreEqual(new FzfSides(Fixed(2), Fixed(2), Fixed(2), Fixed(2)), SidesOf(sizes, option));
    }

    [TestMethod]
    [DataRow("margin")]
    [DataRow("padding")]
    public void From_TwoSizes_AreTopAndBottomThenRightAndLeft(string option)
    {
        FzfSizes sizes = SizesOf($"--{option}=1,2%");

        Assert.AreEqual(new FzfSides(Fixed(1), Percent(2), Fixed(1), Percent(2)), SidesOf(sizes, option));
    }

    [TestMethod]
    [DataRow("margin")]
    [DataRow("padding")]
    public void From_ThreeSizes_AreTopThenRightAndLeftThenBottom(string option)
    {
        FzfSizes sizes = SizesOf($"--{option}=1,2,3");

        Assert.AreEqual(new FzfSides(Fixed(1), Fixed(2), Fixed(3), Fixed(2)), SidesOf(sizes, option));
    }

    [TestMethod]
    [DataRow("margin")]
    [DataRow("padding")]
    public void From_FourSizes_AreTopRightBottomLeft(string option)
    {
        FzfSizes sizes = SizesOf($"--{option}=1,2,3,10%");

        Assert.AreEqual(new FzfSides(Fixed(1), Fixed(2), Fixed(3), Percent(10)), SidesOf(sizes, option));
    }

    [TestMethod]
    [DataRow("margin")]
    [DataRow("padding")]
    public void From_SizesThenNoForm_ClearsTheSides(string option)
    {
        FzfSizes sizes = SizesOf($"--{option}=1,2", $"--no-{option}");

        Assert.AreEqual(FzfSides.None, SidesOf(sizes, option));
    }

    [TestMethod]
    [DataRow("default", FzfLayout.Default)]
    [DataRow("reverse", FzfLayout.Reverse)]
    [DataRow("reverse-list", FzfLayout.ReverseList)]
    public void From_LayoutWord_GivesItsLayout(string word, FzfLayout layout)
    {
        Assert.AreEqual(layout, SizesOf("--layout=" + word).Layout);
    }

    [TestMethod]
    public void From_Reverse_IsTheReverseLayout()
    {
        Assert.AreEqual(FzfLayout.Reverse, SizesOf("--layout=reverse-list", "--reverse").Layout);
    }

    [TestMethod]
    public void From_ReverseThenNoReverse_IsTheDefaultLayout()
    {
        Assert.AreEqual(FzfLayout.Default, SizesOf("--reverse", "--no-reverse").Layout);
    }

    [TestMethod]
    public void From_NoReverseThenLayout_KeepsTheLaterLayout()
    {
        Assert.AreEqual(FzfLayout.ReverseList, SizesOf("--no-reverse", "--layout", "reverse-list").Layout);
    }

    [TestMethod]
    public void From_DefaultOptionsThenCommandLine_AppliesTheCommandLineLast()
    {
        FzfSizes sizes = FzfSizes.From(OptionsOf("--reverse --height=50%", "--layout=default"));

        Assert.AreEqual(FzfLayout.Default, sizes.Layout);
        Assert.AreEqual(new FzfHeight(Percent(50), false, false), sizes.Height);
    }

    [TestMethod]
    [DataRow("--tmux")]
    [DataRow("--popup")]
    public void From_PopupWithoutValue_IsCentredAtHalfSize(string option)
    {
        Assert.AreEqual(new FzfPopup(FzfPopupPosition.Center, Percent(50), Percent(50), false), SizesOf(option).Popup);
    }

    [TestMethod]
    [DataRow("center", FzfPopupPosition.Center, 50.0, 50.0)]
    [DataRow("top", FzfPopupPosition.Up, 100.0, 50.0)]
    [DataRow("up", FzfPopupPosition.Up, 100.0, 50.0)]
    [DataRow("bottom", FzfPopupPosition.Down, 100.0, 50.0)]
    [DataRow("down", FzfPopupPosition.Down, 100.0, 50.0)]
    [DataRow("left", FzfPopupPosition.Left, 50.0, 100.0)]
    [DataRow("right", FzfPopupPosition.Right, 50.0, 100.0)]
    public void From_PopupPosition_TakesItsDefaultSizes(string position, FzfPopupPosition expected, double width, double height)
    {
        Assert.AreEqual(new FzfPopup(expected, Percent(width), Percent(height), false), SizesOf("--tmux=" + position).Popup);
    }

    [TestMethod]
    [DataRow("center,30%", 30.0, 30.0)]
    [DataRow("top,30%", 100.0, 30.0)]
    [DataRow("down,30%", 100.0, 30.0)]
    [DataRow("left,30%", 30.0, 100.0)]
    [DataRow("right,30%", 30.0, 100.0)]
    [DataRow("30%", 30.0, 30.0)]
    public void From_PopupWithOneSize_SetsTheSideThePositionLeavesFree(string value, double width, double height)
    {
        FzfPopup popup = SizesOf("--tmux=" + value).Popup!;

        Assert.AreEqual(Percent(width), popup.Width);
        Assert.AreEqual(Percent(height), popup.Height);
    }

    [TestMethod]
    public void From_PopupWithTwoSizes_TakesWidthThenHeight()
    {
        Assert.AreEqual(new FzfPopup(FzfPopupPosition.Up, Percent(80), Fixed(20), true), SizesOf("--popup=top,80%,20,border-native").Popup);
    }

    [TestMethod]
    public void From_PopupWithoutPositionAndTwoSizes_IsCentred()
    {
        Assert.AreEqual(new FzfPopup(FzfPopupPosition.Center, Fixed(40), Fixed(10), false), SizesOf("--tmux=40:10").Popup);
    }

    [TestMethod]
    public void From_PopupWithThreeSizes_ChecksTheFirstAndKeepsTheDefaults()
    {
        Assert.AreEqual(FzfPopup.Default, SizesOf("--tmux=center,1,2,3").Popup);
    }

    [TestMethod]
    public void From_PopupOfOnlyBorderNative_IsTheDefaultWithANativeBorder()
    {
        Assert.AreEqual(FzfPopup.Default with { BorderNative = true }, SizesOf("--tmux=border-native").Popup);
    }

    [TestMethod]
    [DataRow("--no-tmux")]
    [DataRow("--no-popup")]
    public void From_PopupThenNoPopup_HasNoPopup(string option)
    {
        Assert.IsNull(SizesOf("--tmux=left", option).Popup);
    }

    [TestMethod]
    [DataRow("height too large (max: 100%)", "--height=150%")]
    [DataRow("not a valid integer: abc", "--height=~abc")]
    [DataRow("not a valid integer: abc", "--height=-abc")]
    [DataRow("height must be non-negative", "--height=--3")]
    [DataRow("not a valid integer: ", "--height=~")]
    [DataRow("height (without %) must be a non-negative integer", "--height=~-1.5")]
    [DataRow("invalid layout (expected: default / reverse / reverse-list)", "--layout=Reverse")]
    [DataRow("invalid margin: 1,2,3,4,5", "--margin=1,2,3,4,5")]
    [DataRow("margin too large (max: 49%)", "--margin=50%")]
    [DataRow("padding must be non-negative", "--padding=-1")]
    [DataRow("invalid popup option: center,x (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])", "--tmux=center,x")]
    [DataRow("invalid popup option: 1,2,3,4,5 (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])", "--tmux=1,2,3,4,5")]
    [DataRow("invalid popup option: left,1,200% (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])", "--tmux=left,1,200%")]
    public void Parse_BadSizeOption_FailsWithFzfsMessage(string message, string argument)
    {
        Assert.AreEqual(message, ErrorOf("-f", "x", argument));
    }

    private static FzfSides SidesOf(FzfSizes sizes, string option) => option == "margin" ? sizes.Margin : sizes.Padding;
}
