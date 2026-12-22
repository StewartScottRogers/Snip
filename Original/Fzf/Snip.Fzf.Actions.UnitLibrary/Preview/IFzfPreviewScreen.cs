using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>The finder's screen as <see cref="FzfPreviewWindow"/> changes it.</summary>
public interface IFzfPreviewScreen
{
    /// <summary>Lays every section out again and redraws it (fzf's <c>resizeWindows</c>).</summary>
    /// <param name="layout">The preview's layout, with its alternative.</param>
    /// <param name="mayShow">Whether the preview is shown when <paramref name="layout"/> is not hidden and there is room for it; otherwise there is no preview window.</param>
    /// <returns>Where the preview went.</returns>
    FzfPreviewPlacement LayOut(FzfPreviewWindowSpec layout, bool mayShow);

    /// <summary>The separator the info line would have with a preview layout, which can stand in for it (a <c>next</c> preview with a border line).</summary>
    /// <param name="layout">The preview's layout, with its alternative.</param>
    /// <param name="hasCommand">Whether there is a preview command.</param>
    /// <returns>The separator.</returns>
    FzfInfoSeparator SeparatorFor(FzfPreviewWindowSpec layout, bool hasCommand);

    /// <summary>Redraws all of the preview's text at the current offset, wrapped as the active layout says.</summary>
    void RedrawPreview();

    /// <summary>Redraws the info line.</summary>
    void RedrawInfo();
}
