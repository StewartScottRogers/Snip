using System.Collections.Immutable;
using Snip.Fzf.Options;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfAdvancedListSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesTheDefaults()
    {
        FzfAdvancedListSettings settings = Settings();

        Assert.AreEqual(FzfAdvancedListSettings.Default, settings);
        Assert.IsFalse(settings.SpansLines);
        Assert.AreEqual(2, settings.SignColumns);
        Assert.AreEqual(2, settings.WrapSignWidth);
    }

    [TestMethod]
    public void From_NoUnicode_GivesTheAsciiSigns()
    {
        FzfAdvancedListSettings settings = Settings("--no-unicode");

        Assert.AreEqual("> ", settings.WrapSign);
        Assert.AreEqual("-", settings.GapLine);
        Assert.AreEqual("|", settings.Scrollbar);
        Assert.AreEqual(":", settings.RawGutter);
        Assert.AreEqual(FzfMultiLineMarkers.Ascii, settings.Markers);
    }

    [TestMethod]
    [DataRow(new[] { "--wrap" }, true, false)]
    [DataRow(new[] { "--wrap=word" }, true, true)]
    [DataRow(new[] { "--wrap=word", "--wrap" }, true, true)]
    [DataRow(new[] { "--wrap=word", "--wrap=char" }, true, false)]
    [DataRow(new[] { "--wrap=word", "--no-wrap" }, false, false)]
    [DataRow(new[] { "--wrap=word", "--no-wrap", "--wrap" }, true, false)]
    public void From_WrapOptions_FoldInOrder(string[] arguments, bool wrap, bool atWords)
    {
        FzfAdvancedListSettings settings = Settings(arguments);

        Assert.AreEqual((wrap, atWords), (settings.Wrap, settings.WrapAtWords));
    }

    [TestMethod]
    [DataRow("wrap-word", true, true)]
    [DataRow("no-wrap-word", true, false)]
    public void From_WrapWordSwitches_ChangeTheMode(string last, bool wrap, bool atWords)
    {
        FzfAdvancedListSettings settings = FzfAdvancedListSettings.From(Ordered(("wrap", "word"), (last, null)), _ => null);

        Assert.AreEqual((wrap, atWords), (settings.Wrap, settings.WrapAtWords));
    }

    [TestMethod]
    [DataRow(new[] { "--multi-line" }, false)]
    [DataRow(new[] { "--read0" }, true)]
    [DataRow(new[] { "--read0", "--no-multi-line" }, false)]
    [DataRow(new[] { "--read0", "--no-multi-line", "--multi-line" }, true)]
    public void From_MultiLine_NeedsRead0(string[] arguments, bool multiLine)
    {
        FzfAdvancedListSettings settings = Settings(arguments);

        Assert.AreEqual(multiLine, settings.MultiLine);
        Assert.AreEqual(multiLine, settings.SpansLines);
    }

    [TestMethod]
    public void From_WrapSignWithTab_ExpandsIt() => Assert.AreEqual("a   b", Settings("--wrap-sign=a\tb", "--tabstop=4").WrapSign);

    [TestMethod]
    [DataRow(new[] { "--gap" }, 1)]
    [DataRow(new[] { "--gap=3" }, 3)]
    [DataRow(new[] { "--gap=3", "--no-gap" }, 0)]
    public void From_GapOptions_FoldInOrder(string[] arguments, int gap) => Assert.AreEqual(gap, Settings(arguments).Gap);

    [TestMethod]
    [DataRow(new[] { "--gap-line=ab" }, "ab")]
    [DataRow(new[] { "--gap-line=a\nb" }, "a")]
    [DataRow(new[] { "--gap-line=ab", "--gap-line" }, "┈")]
    public void From_GapLineOptions_FoldInOrder(string[] arguments, string line) => Assert.AreEqual(line, Settings(arguments).GapLine);

    [TestMethod]
    public void From_NoGapLine_LeavesTheGapEmpty() =>
        Assert.AreEqual(string.Empty, FzfAdvancedListSettings.From(Ordered(("no-gap-line", null)), _ => null).GapLine);

    [TestMethod]
    [DataRow(new[] { "--scrollbar=XY" }, "X")]
    [DataRow(new[] { "--no-scrollbar" }, "")]
    [DataRow(new[] { "--no-scrollbar", "--scrollbar" }, "│")]
    [DataRow(new[] { "--style=minimal" }, "")]
    [DataRow(new[] { "--no-scrollbar", "--style=full" }, "│")]
    public void From_ScrollbarOptions_FoldInOrder(string[] arguments, string scrollbar) => Assert.AreEqual(scrollbar, Settings(arguments).Scrollbar);

    [TestMethod]
    public void From_OtherOptions_AreRead()
    {
        FzfAdvancedListSettings settings = Settings("--read0", "--no-multi-line", "--freeze-left=2", "--freeze-right=3", "--jump-labels=xy", "--raw", "--gutter-raw=!");

        Assert.IsFalse(settings.MultiLine);
        Assert.IsFalse(settings.SpansLines);
        Assert.AreEqual((2, 3), (settings.FreezeLeft, settings.FreezeRight));
        Assert.AreEqual("xy", settings.JumpLabels);
        Assert.IsTrue(settings.Raw);
        Assert.AreEqual("!", settings.RawGutter);
    }

    private static FzfAdvancedListSettings Settings(params string[] arguments) =>
        FzfAdvancedListSettings.From(FzfStylesMeasured.OptionsOf(arguments), _ => null);

    /// <summary>Options as the parser would keep them, for switches it does not take yet.</summary>
    private static FzfOptions Ordered(params (string Name, string? Value)[] options) => FzfOptions.Default with
    {
        InteractiveOrder = [.. options.Select(option => KeyValuePair.Create(option.Name, option.Value))],
        InteractiveSettings = options.ToImmutableDictionary(option => option.Name, option => option.Value),
    };
}
