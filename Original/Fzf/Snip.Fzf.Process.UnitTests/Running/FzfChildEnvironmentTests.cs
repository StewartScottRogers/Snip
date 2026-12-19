namespace Snip.Fzf.Process.Running;

/// <summary>
/// The <c>FZF_*</c> variables fzf 0.76.0 exports, measured on 2026-12-18 with <c>env | grep ^FZF_</c> run by
/// <c>execute</c> and by <c>--preview</c> (the Linux binary in WSL on a 40 by 10 pseudo-terminal, the Windows
/// binary in its console), three items, query <c>rs</c>.
/// </summary>
[TestClass]
public sealed class FzfChildEnvironmentTests
{
    private static readonly FzfEnvironmentState MeasuredPreviewState = new()
    {
        Query = "rs",
        Action = "start",
        IdleTime = TimeSpan.FromMilliseconds(502),
        Prompt = "> ",
        Pointer = "▌",
        TotalCount = 3,
        MatchCount = 2,
        Lines = 10,
        Columns = 40,
        Position = 1,
        CurrentItem = "src/lib.rs",
        Preview = new FzfPreviewArea(8, 16, 1, 22),
    };

    [TestMethod]
    public void For_PreviewCommand_ExportsMeasuredSetInFzfsOrder()
    {
        IReadOnlyList<KeyValuePair<string, string>> variables = FzfChildEnvironment.For(MeasuredPreviewState, forPreview: true);

        CollectionAssert.AreEqual(
            new[]
            {
                "FZF_QUERY=rs", "FZF_ACTION=start", "FZF_KEY=", "FZF_IDLE_TIME=0", "FZF_IDLE_TIME_MS=502", "FZF_PROMPT=> ",
                "FZF_GHOST=", "FZF_POINTER=▌", "FZF_PREVIEW_LABEL=", "FZF_BORDER_LABEL=", "FZF_LIST_LABEL=",
                "FZF_INPUT_LABEL=", "FZF_HEADER_LABEL=", "FZF_DIRECTION=up", "FZF_INPUT_STATE=enabled",
                "FZF_TOTAL_COUNT=3", "FZF_MATCH_COUNT=2", "FZF_SELECT_COUNT=0", "FZF_LINES=10", "FZF_COLUMNS=40",
                "FZF_POS=1", "FZF_CURRENT_ITEM=src/lib.rs", "FZF_CLICK_HEADER_LINE=0", "FZF_CLICK_HEADER_COLUMN=0",
                "FZF_CLICK_FOOTER_LINE=0", "FZF_CLICK_FOOTER_COLUMN=0", "LINES=8", "COLUMNS=16",
                "FZF_PREVIEW_LINES=8", "FZF_PREVIEW_COLUMNS=16", "FZF_PREVIEW_TOP=1", "FZF_PREVIEW_LEFT=22",
            },
            Flatten(variables));
    }

    [TestMethod]
    public void For_ExecuteCommand_LeavesOutLinesAndColumns()
    {
        IReadOnlyList<KeyValuePair<string, string>> variables = FzfChildEnvironment.For(MeasuredPreviewState, forPreview: false);

        Assert.DoesNotContain("LINES=8", Flatten(variables));
        Assert.DoesNotContain("COLUMNS=16", Flatten(variables));
        Assert.Contains("FZF_PREVIEW_LINES=8", Flatten(variables));
    }

    [TestMethod]
    public void For_Always_NeverExportsListenVariables()
    {
        string[] names = [.. FzfChildEnvironment.For(MeasuredPreviewState, forPreview: true).Select(variable => variable.Key)];

        Assert.DoesNotContain("FZF_PORT", names);
        Assert.DoesNotContain("FZF_SOCK", names);
        Assert.DoesNotContain("FZF_API_KEY", names);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void For_PreviewWithoutLines_ExportsNoPreviewVariables(int lines)
    {
        FzfEnvironmentState state = MeasuredPreviewState with { Preview = new FzfPreviewArea(lines, 16, 1, 22) };

        string[] names = [.. FzfChildEnvironment.For(state, forPreview: true).Select(variable => variable.Key)];

        Assert.IsFalse(names.Any(name => name.Contains("LINES", StringComparison.Ordinal) && name != "FZF_LINES"));
        Assert.DoesNotContain("FZF_PREVIEW_TOP", names);
    }

    [TestMethod]
    public void For_NoPreviewNoCurrentItem_ExportsNeither()
    {
        FzfEnvironmentState state = MeasuredPreviewState with { Preview = null, CurrentItem = null, MatchCount = 0, Position = 0 };

        string[] flattened = Flatten(FzfChildEnvironment.For(state, forPreview: true));

        Assert.AreEqual("FZF_CLICK_FOOTER_COLUMN=0", flattened[^1]);
        Assert.IsFalse(flattened.Any(variable => variable.StartsWith("FZF_CURRENT_ITEM=", StringComparison.Ordinal)));
        Assert.Contains("FZF_POS=0", flattened);
    }

    [TestMethod]
    public void For_CurrentItemWithNul_LeavesItOut()
    {
        FzfEnvironmentState state = MeasuredPreviewState with { CurrentItem = "a\0b" };

        Assert.IsFalse(FzfChildEnvironment.For(state, forPreview: false).Any(variable => variable.Key == "FZF_CURRENT_ITEM"));
    }

    [TestMethod]
    public void For_CurrentItemOverLimit_LeavesItOut()
    {
        FzfEnvironmentState atLimit = MeasuredPreviewState with { CurrentItem = new string('é', FzfChildEnvironment.MaximumCurrentItemBytes / 2) };
        FzfEnvironmentState overLimit = MeasuredPreviewState with { CurrentItem = new string('é', (FzfChildEnvironment.MaximumCurrentItemBytes / 2) + 1) };

        Assert.IsTrue(FzfChildEnvironment.For(atLimit, forPreview: false).Any(variable => variable.Key == "FZF_CURRENT_ITEM"));
        Assert.IsFalse(FzfChildEnvironment.For(overLimit, forPreview: false).Any(variable => variable.Key == "FZF_CURRENT_ITEM"));
    }

    [TestMethod]
    public void For_EveryOptionalSetting_ExportsItInFzfsOrder()
    {
        FzfEnvironmentState state = new()
        {
            Query = "q",
            Action = "execute",
            Key = "ctrl-space",
            IdleTime = TimeSpan.FromMilliseconds(2999),
            Prompt = "P> ",
            Ghost = "type",
            Pointer = ">",
            PreviewLabel = "pv",
            BorderLabel = "bd",
            ListLabel = "ls",
            InputLabel = "in",
            HeaderLabel = "hd",
            IsDefaultLayout = false,
            Nth = "1..2",
            WithNth = "2",
            Raw = true,
            CurrentItemMatches = true,
            Wrap = true,
            WrapWord = true,
            InputDisabled = true,
            SelectCount = 2,
            ClickHeaderLine = 3,
            ClickHeaderColumn = 4,
            ClickFooterLine = 1,
            ClickFooterColumn = 2,
            ClickHeaderWord = "NAME",
            ClickHeaderNth = "4..",
            ClickFooterWord = "foot",
        };

        string[] flattened = Flatten(FzfChildEnvironment.For(state, forPreview: false, info: "running"));

        CollectionAssert.AreEqual(
            new[]
            {
                "FZF_QUERY=q", "FZF_ACTION=execute", "FZF_KEY=ctrl-space", "FZF_IDLE_TIME=2", "FZF_IDLE_TIME_MS=2999",
                "FZF_PROMPT=P> ", "FZF_GHOST=type", "FZF_POINTER=>", "FZF_PREVIEW_LABEL=pv", "FZF_BORDER_LABEL=bd",
                "FZF_LIST_LABEL=ls", "FZF_INPUT_LABEL=in", "FZF_HEADER_LABEL=hd", "FZF_DIRECTION=down", "FZF_NTH=1..2",
                "FZF_WITH_NTH=2", "FZF_RAW=1", "FZF_WRAP=word", "FZF_INPUT_STATE=disabled", "FZF_TOTAL_COUNT=0",
                "FZF_MATCH_COUNT=0", "FZF_SELECT_COUNT=2", "FZF_LINES=0", "FZF_COLUMNS=0", "FZF_POS=0",
                "FZF_CLICK_HEADER_LINE=3", "FZF_CLICK_HEADER_COLUMN=4", "FZF_CLICK_FOOTER_LINE=1",
                "FZF_CLICK_FOOTER_COLUMN=2", "FZF_CLICK_HEADER_WORD=NAME", "FZF_CLICK_HEADER_NTH=4..",
                "FZF_CLICK_FOOTER_WORD=foot", "FZF_INFO=running",
            },
            flattened);
    }

    [TestMethod]
    public void For_RawWithoutMatchCharacterWrapHiddenInput_ExportsTheirOtherValues()
    {
        FzfEnvironmentState state = MeasuredPreviewState with { Raw = true, Wrap = true, InputHidden = true, InputDisabled = true };

        string[] flattened = Flatten(FzfChildEnvironment.For(state, forPreview: false));

        Assert.Contains("FZF_RAW=0", flattened);
        Assert.Contains("FZF_WRAP=char", flattened);
        Assert.Contains("FZF_INPUT_STATE=hidden", flattened);
    }

    [TestMethod]
    public void For_NullState_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfChildEnvironment.For(null!, forPreview: false));
    }

    [TestMethod]
    public void For_NullInfo_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfChildEnvironment.For(MeasuredPreviewState, forPreview: false, info: null!));
    }

    private static string[] Flatten(IReadOnlyList<KeyValuePair<string, string>> variables) =>
        [.. variables.Select(variable => $"{variable.Key}={variable.Value}")];
}
