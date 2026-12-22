namespace Snip.Fzf.Actions.Preview;

/// <summary>What <c>change-preview-window</c> changed, as fzf's <c>previewOpts.compare</c> tells.</summary>
internal enum FzfPreviewLayoutDifference
{
    /// <summary>Nothing that shows.</summary>
    None,

    /// <summary>How the text is drawn inside the window: wrapping, header lines, scroll position shown, scroll start.</summary>
    Text,

    /// <summary>The window itself, or possibly: size, position, border, hidden, or which of two layouts is used.</summary>
    Window,
}
