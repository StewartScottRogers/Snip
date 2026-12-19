namespace Snip.Fzf.Options.Typed.PreviewWindow;

/// <summary>Where <c>--preview-window</c> puts the preview, fzf 0.76.0's <c>windowPosition</c>.</summary>
public enum FzfPreviewPosition
{
    /// <summary><c>up</c> or <c>top</c>: above the list.</summary>
    Up,

    /// <summary><c>down</c> or <c>bottom</c>: below the list.</summary>
    Down,

    /// <summary><c>left</c>: left of the list.</summary>
    Left,

    /// <summary><c>right</c>: right of the list, the default.</summary>
    Right,

    /// <summary><c>next</c>: beside the input section, on the list's side.</summary>
    Next,
}
