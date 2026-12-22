namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// Each <c>change-NAME(...)</c> sets its setting. Measured on fzf 0.76.0 (Linux, WSL, tmux, 2026-12-21, input
/// <c>a x</c>, <c>b y</c>, <c>c z</c>), the settings read from the <c>FZF_*</c> variables of an <c>execute-silent</c>.
/// </summary>
[TestClass]
public sealed class FzfChangeSettingActionTests
{
    private static readonly Dictionary<string, Func<FakeSettingsFinder, string>> TextSettings = new()
    {
        ["prompt"] = finder => finder.Prompt,
        ["ghost"] = finder => finder.Ghost,
        ["info-command"] = finder => finder.InfoCommand,
        ["border-label"] = finder => finder.BorderLabel,
        ["list-label"] = finder => finder.ListLabel,
        ["input-label"] = finder => finder.InputLabel,
        ["header-label"] = finder => finder.HeaderLabel,
        ["footer-label"] = finder => finder.FooterLabel,
        ["preview-label"] = finder => finder.PreviewLabel,
        ["pointer"] = finder => finder.Pointer,
        ["header"] = finder => string.Join("|", finder.Header),
        ["footer"] = finder => string.Join("|", finder.Footer),
    };

    [TestMethod]
    [DataRow("prompt")]
    [DataRow("ghost")]
    [DataRow("info-command")]
    [DataRow("border-label")]
    [DataRow("list-label")]
    [DataRow("input-label")]
    [DataRow("header-label")]
    [DataRow("footer-label")]
    [DataRow("preview-label")]
    [DataRow("pointer")]
    [DataRow("header")]
    [DataRow("footer")]
    public async Task ChangeAndTransform_SetTheSetting_AndNoOther(string name)
    {
        TransformHarness changed = new();
        TransformHarness transformed = new TransformHarness().Printing("X\n");
        Dictionary<string, string> expected = TextSettings.ToDictionary(setting => setting.Key, setting => setting.Value(changed.Finder));
        expected[name] = "X";

        await changed.Run($"change-{name}", "X");
        await transformed.Run($"transform-{name}", "cmd");

        foreach ((string setting, Func<FakeSettingsFinder, string> read) in TextSettings)
        {
            Assert.AreEqual(expected[setting], read(changed.Finder), setting);
            Assert.AreEqual(expected[setting], read(transformed.Finder), setting);
        }

        Assert.IsEmpty(changed.Runner.Requests);
    }

    [TestMethod]
    public async Task Change_WithoutAnArgument_EmptiesTheSetting()
    {
        TransformHarness harness = new();

        await harness.Run("change-prompt", null);

        Assert.AreEqual(string.Empty, harness.Finder.Prompt);
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("h1", 1)]
    [DataRow("h1\nh2\n", 2)]
    [DataRow("h1\nh2\n\n", 3)]
    public async Task ChangeHeader_TakesEveryLine_LessOneFinalLineFeed(string text, int lines)
    {
        TransformHarness harness = new();

        await harness.Run("change-header", text);

        Assert.HasCount(lines, harness.Finder.Header);
    }

    [TestMethod]
    [DataRow("abc", ">")]
    [DataRow("ab", "ab")]
    [DataRow("", "")]
    public async Task ChangePointer_WiderThanTwoColumns_IsIgnored(string text, string pointer)
    {
        TransformHarness harness = new();

        await harness.Run("change-pointer", text);

        Assert.AreEqual(pointer, harness.Finder.Pointer);
    }

    [TestMethod]
    public async Task ChangeHeaderLines_UnmarksTheItemsThatBecomeHeader_AndSearchesAgain()
    {
        TransformHarness harness = new();
        harness.Selection.Select(FakeSettingsFinder.Item(0, "a"));
        harness.Selection.Select(FakeSettingsFinder.Item(1, "b"));

        await harness.Run("change-header-lines", "1");

        Assert.AreEqual(1, harness.Finder.HeaderLines);
        Assert.AreEqual(1, harness.Finder.Searches);
        Assert.IsFalse(harness.Selection.IsMarked(0));
        Assert.IsTrue(harness.Selection.IsMarked(1));
    }

    [TestMethod]
    [DataRow("-1")]
    [DataRow("x")]
    [DataRow("")]
    [DataRow("2")]
    public async Task ChangeHeaderLines_InvalidOrTheSame_ChangesNothing(string text)
    {
        TransformHarness harness = new();
        harness.Finder.HeaderLines = 2;

        await harness.Run("change-header-lines", text);

        Assert.AreEqual(2, harness.Finder.HeaderLines);
        Assert.AreEqual(0, harness.Finder.Searches);
    }
}
