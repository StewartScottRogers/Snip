using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// The finder's screen and preview command runner, recording what the preview asked for. A threshold above
/// <see cref="Size"/> chooses the alternative, as fzf's layout does.
/// </summary>
internal sealed class FakePreviewScreen : IFzfPreviewScreen, IFzfPreviewCommands
{
    /// <summary>Gets what was asked for since the last <see cref="TakeCalls"/>.</summary>
    private readonly List<string> calls = [];

    /// <summary>Gets or sets the preview's width or height, which thresholds are compared with.</summary>
    public int Size { get; set; } = 30;

    /// <summary>Gets or sets the lines of the window's text.</summary>
    public int Height { get; set; } = 12;

    /// <summary>Gets or sets the separator for a layout.</summary>
    public Func<FzfPreviewWindowSpec, FzfInfoSeparator> Separator { get; set; } = _ => new FzfInfoSeparator(true, 1);

    public List<FzfPreviewRequest> Runs { get; } = [];

    /// <summary>Gets the layout last drawn.</summary>
    public FzfPreviewWindowSpec? Drawn { get; private set; }

    /// <summary>The calls since the last time this was asked, '|' between them.</summary>
    public string TakeCalls()
    {
        string taken = string.Join("|", calls);
        calls.Clear();
        return taken;
    }

    public FzfPreviewPlacement LayOut(FzfPreviewWindowSpec layout, bool mayShow)
    {
        calls.Add("lay out");
        Drawn = null;
        if (!mayShow)
        {
            return new FzfPreviewPlacement(false, null);
        }

        bool usesAlternative = layout.Size.Value > 0 && layout.Alternative is not null && Size < layout.Threshold;
        FzfPreviewWindowSpec chosen = usesAlternative ? layout.Alternative! : layout;
        Drawn = chosen.Hidden || chosen.Size.Value == 0 ? null : chosen;
        return new FzfPreviewPlacement(usesAlternative, Drawn is null ? null : Height);
    }

    public FzfInfoSeparator SeparatorFor(FzfPreviewWindowSpec layout, bool hasCommand) =>
        hasCommand ? Separator(layout) : new FzfInfoSeparator(true, 1);

    public void RedrawPreview() => calls.Add("redraw");

    public void RedrawInfo() => calls.Add("redraw info");

    public void Run(FzfPreviewRequest request)
    {
        Runs.Add(request);
        calls.Add(request.Command.IsRunnable ? $"run {request.Command.Command} at {request.ScrollOffset}" : "run nothing");
    }

    public void Cancel() => calls.Add("cancel");
}
