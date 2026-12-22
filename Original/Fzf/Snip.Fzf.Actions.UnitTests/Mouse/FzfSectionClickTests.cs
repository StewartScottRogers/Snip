using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Query;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>Clicks on the header and footer and the word each hits, measured as <see cref="MouseHarness"/> says with <c>$FZF_CLICK_HEADER_*</c> and <c>$FZF_CLICK_FOOTER_*</c>.</summary>
[TestClass]
public sealed class FzfSectionClickTests
{
    private const string HeaderBinding = "click-header:execute-silent(H)";

    [TestMethod]
    [DataRow("d:8:8 u:8:8", "", "1:6 bar 2")]
    [DataRow("d:12:8 u:12:8", "", "1:10 baz 3..")]
    [DataRow("d:6:8 u:6:8", "", "1:4")]
    [DataRow("r:8:8 R:8:8", "", "1:6 bar 2", DisplayName = "the right button too")]
    [DataRow("d:8:8 u:9:8", "", "", DisplayName = "not when released elsewhere")]
    [DataRow("d:2:8 u:2:8", "", "", DisplayName = "not left of the text")]
    [DataRow("d:8:9 u:8:9", "", "", DisplayName = "not on the counter's line")]
    [DataRow("d:8:10 u:8:10", "--header-first", "1:6 bar 2", DisplayName = "--header-first")]
    [DataRow("d:8:8 u:8:8", "--header-first", "", DisplayName = "the counter's line under --header-first")]
    [DataRow("d:8:9 u:8:9", "--no-input", "", DisplayName = "an item above the header")]
    [DataRow("d:8:10 u:8:10", "--no-input", "1:6 bar 2", DisplayName = "no input")]
    [DataRow("d:7:7 u:7:7", "--header-border", "1:5 bar 2")]
    [DataRow("d:3:7 u:3:7", "--header-border", "1:1 foo 1")]
    [DataRow("d:2:7 u:2:7", "--header-border", "", DisplayName = "on the header's border")]
    [DataRow("d:8:7 u:8:7", "--list-border --header-border inline", "1:4")]
    public async Task HandleAsync_ClickOnTheHeaderText_RaisesClickHeader(string script, string options, string expected)
    {
        MouseHarness finder = new(5, ["--header", "foo bar baz", "--bind", HeaderBinding, .. options.Split(' ', StringSplitOptions.RemoveEmptyEntries)]);

        await finder.PlayAsync(script);

        FzfHeaderText header = new(["foo bar baz"], [], FzfLayout.Default, FzfFieldDelimiter.Awk, 8);
        Assert.AreEqual(expected, HeaderClick(finder, header));
        Assert.HasCount(expected.Length == 0 ? 0 : 1, finder.Log);
    }

    [TestMethod]
    [DataRow("d:3:6 u:3:6", "", "1:1 2 1")]
    [DataRow("d:3:7 u:3:7", "", "2:1 1 2")]
    [DataRow("d:3:8 u:3:8", "", "3:1 foo 3")]
    [DataRow("d:3:3 u:3:3", "--layout reverse", "1:1 foo 1")]
    [DataRow("d:3:4 u:3:4", "--layout reverse", "2:1 1 3")]
    [DataRow("d:3:5 u:3:5", "--layout reverse", "3:1 2 4..")]
    [DataRow("d:3:1 u:3:1", "--layout reverse-list", "1:1 1 1")]
    [DataRow("d:3:2 u:3:2", "--layout reverse-list", "2:1 2 2")]
    [DataRow("d:3:8 u:3:8", "--layout reverse-list", "3:1 foo 3")]
    public async Task HandleAsync_ClickOnTheHeaderLines_CountsLinesAndWordsFromTheTop(string script, string options, string expected)
    {
        MouseHarness finder = new(5, ["--header", "foo bar", "--header-lines", "2", "--bind", HeaderBinding, .. options.Split(' ', StringSplitOptions.RemoveEmptyEntries)]);

        await finder.PlayAsync(script);

        Assert.AreEqual(expected, HeaderClick(finder, new(["foo bar"], ["1", "2"], finder.Finder.LayoutSettings.Layout, FzfFieldDelimiter.Awk, 8)));
    }

    [TestMethod]
    [DataRow("--style full", "HeaderLines", 1)]
    [DataRow("--style full", "Header", 2)]
    [DataRow("--style full --layout reverse", "HeaderLines", 2)]
    [DataRow("--style full --layout reverse", "Header", 1)]
    public async Task HandleAsync_ClickInEitherHeaderWindow_CountsTheOtherWindowsLinesAbove(string options, string window, int line)
    {
        MouseHarness finder = new(new Terminal.Model.TerminalSize(40, 20), 5, string.Empty, ["--header", "foo bar", "--header-lines", "1", "--header-lines-border", "--bind", HeaderBinding, .. options.Split(' ')]);
        Render.Layout.FzfSection section = (window == "Header" ? finder.Finder.Layout.Header : finder.Finder.Layout.HeaderLines)!;

        string cell = $"{section.Content.Left + 5}:{section.Content.Top + 1}";
        await finder.PlayAsync($"d:{cell} u:{cell}");

        Assert.AreEqual(line, finder.Clicks.HeaderLine);
        Assert.HasCount(1, finder.Log);
    }

    [TestMethod]
    [DataRow("d:8:1 u:8:1", "1:6 bar")]
    [DataRow("d:3:1 u:3:1", "1:1 foo")]
    [DataRow("d:7:1 u:7:1", "1:5")]
    public async Task HandleAsync_ClickOnTheFooter_RaisesClickFooter(string script, string expected)
    {
        MouseHarness finder = new(5, "--footer", "foo  bar", "--bind", "click-footer:execute-silent(F)");

        await finder.PlayAsync(script);

        string? word = FzfClickedWords.InFooter(["foo  bar"], 8, finder.Clicks.FooterLine, finder.Clicks.FooterColumn);
        Assert.AreEqual(expected, $"{finder.Clicks.FooterLine}:{finder.Clicks.FooterColumn} {word}".TrimEnd());
        Assert.HasCount(1, finder.Log);
    }

    [TestMethod]
    public async Task HandleAsync_ClickLeftOfTheFooterText_RaisesNothing()
    {
        MouseHarness finder = new(5, "--footer", "foo  bar", "--bind", "click-footer:execute-silent(F)");

        await finder.PlayAsync("d:2:1 u:2:1");

        Assert.AreEqual(0, finder.Clicks.FooterLine);
        Assert.IsEmpty(finder.Log);
    }

    [TestMethod]
    public void Forget_AfterClicks_GoesBackToZero()
    {
        FzfSectionClicks clicks = new();
        clicks.ClickHeader(2, 3);
        clicks.ClickFooter(4, 5);

        clicks.ForgetHeader();
        clicks.ForgetFooter();

        Assert.AreEqual((0, 0, 0, 0), (clicks.HeaderLine, clicks.HeaderColumn, clicks.FooterLine, clicks.FooterColumn));
    }

    private static string HeaderClick(MouseHarness finder, FzfHeaderText header)
    {
        FzfSectionClicks clicks = finder.Clicks;
        FzfClickedHeaderWord? word = FzfClickedWords.InHeader(header, clicks.HeaderLine, clicks.HeaderColumn);
        return clicks.HeaderLine == 0 ? string.Empty : $"{clicks.HeaderLine}:{clicks.HeaderColumn} {word?.Word} {word?.Nth}".TrimEnd();
    }
}
