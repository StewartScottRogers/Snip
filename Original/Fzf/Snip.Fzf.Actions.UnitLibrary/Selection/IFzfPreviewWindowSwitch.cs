namespace Snip.Fzf.Actions.Selection;

/// <summary>The preview window as <c>close</c> sees it: it hides an open preview before it aborts.</summary>
public interface IFzfPreviewWindowSwitch
{
    /// <summary>Gets a value indicating whether a preview window is on the screen (fzf's <c>hasPreviewWindow</c>).</summary>
    bool IsPreviewShown { get; }

    /// <summary>Hides the preview window, as <c>toggle-preview</c> does when it is shown.</summary>
    void HidePreview();
}
