using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The rows of a height that follows the candidates (<c>--height=~N</c>), as fzf 0.76.0's <c>MaxFitAndPad</c> and the start
/// of its <c>Loop</c> work them out (<c>src/terminal.go</c>, MIT).
/// </summary>
internal sealed class FzfAdaptiveHeight
{
    private readonly int aroundList;
    private readonly int outsideSections;
    private readonly FzfSection? preview;
    private readonly FzfPreviewWindowSpec previewSpec;

    /// <summary>Measures how many results the tallest finder has room for.</summary>
    /// <param name="terminalSize">The terminal's size.</param>
    /// <param name="settings">The sections and the height.</param>
    public FzfAdaptiveHeight(TerminalSize terminalSize, FzfLayoutSettings settings)
    {
        int mostRows = FzfFinderHeight.Rows(terminalSize.Rows, settings);
        TerminalSize tallest = new(terminalSize.Columns, mostRows);
        FzfScreenLayout layout = FzfScreenLayout.Compute(tallest, settings with { HasPreviewCommand = false });
        MostItems = FzfFinderComposer.ListAreaOf(layout, settings.Layout).Rows;
        outsideSections = mostRows - SectionRows(layout);
        aroundList = mostRows - MostItems - outsideSections;
        FzfScreenLayout withPreview = FzfScreenLayout.Compute(tallest, settings);
        preview = withPreview.Preview;
        previewSpec = withPreview.ActivePreview;
    }

    /// <summary>Gets how many results fit the tallest finder; the finder starts once there are that many.</summary>
    public int MostItems { get; }

    /// <summary>The rows the finder takes for some candidates.</summary>
    /// <param name="items">How many candidates there were when it started.</param>
    /// <param name="terminalRows">The terminal's rows.</param>
    /// <returns>The rows.</returns>
    public int RowsFor(int items, int terminalRows)
    {
        int content = Math.Min(items, MostItems) + aroundList;
        return Math.Clamp(WithPreview(content) + outsideSections, 1, terminalRows);
    }

    private static int SectionRows(FzfScreenLayout layout)
    {
        FzfRectangle[] windows = [.. new[] { layout.List, layout.Input, layout.Header, layout.HeaderLines, layout.Footer }.OfType<FzfSection>().Select(section => section.Window)];
        return windows.Max(window => window.Top + window.Height) - windows.Min(window => window.Top);
    }

    private static int BorderLines(FzfSection section) => (section.Border.HasTop() ? 1 : 0) + (section.Border.HasBottom() ? 1 : 0);

    private int WithPreview(int content)
    {
        if (preview is null)
        {
            return content;
        }

        if (previewSpec.Position is FzfPreviewPosition.Left or FzfPreviewPosition.Right)
        {
            return Math.Max(content, 1 + BorderLines(preview));
        }

        double size = previewSpec.Size.Value;
        return previewSpec.Size.IsPercent
            ? Math.Max(content + 1 + BorderLines(preview), (int)(content * 100.0 / (100.0 - size)))
            : content + (int)size + BorderLines(preview);
    }
}
