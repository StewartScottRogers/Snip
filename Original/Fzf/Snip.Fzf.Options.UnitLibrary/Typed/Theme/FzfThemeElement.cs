namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>An element of fzf 0.76.0's colour theme (a field of <c>tui.ColorTheme</c>), with the <c>--color</c> names that set it.</summary>
public enum FzfThemeElement
{
    /// <summary><c>query</c>, <c>input</c>, <c>input-fg</c>: the query text.</summary>
    Input,

    /// <summary><c>ghost</c>: the ghost text shown in an empty query.</summary>
    Ghost,

    /// <summary><c>disabled</c>: the query text when search is disabled.</summary>
    Disabled,

    /// <summary><c>fg</c>: the text.</summary>
    Fg,

    /// <summary><c>bg</c>: the background.</summary>
    Bg,

    /// <summary><c>list-fg</c>: the list section's text.</summary>
    ListFg,

    /// <summary><c>list-bg</c>: the list section's background.</summary>
    ListBg,

    /// <summary><c>alt-bg</c>: the background of every other line.</summary>
    AltBg,

    /// <summary><c>nth</c>: the parts of a line <c>--nth</c> selects (attributes only).</summary>
    Nth,

    /// <summary><c>nomatch</c>: the text of lines that do not match.</summary>
    Nomatch,

    /// <summary><c>selected-fg</c>: the text of selected lines.</summary>
    SelectedFg,

    /// <summary><c>selected-bg</c>: the background of selected lines.</summary>
    SelectedBg,

    /// <summary><c>selected-hl</c>: the matched text of selected lines.</summary>
    SelectedHighlight,

    /// <summary><c>preview-fg</c>: the preview's text.</summary>
    PreviewFg,

    /// <summary><c>preview-bg</c>: the preview's background.</summary>
    PreviewBg,

    /// <summary><c>current-bg</c>, <c>bg+</c>: the current line's background (fzf's <c>DarkBg</c>).</summary>
    CurrentBg,

    /// <summary><c>gutter</c>: the gutter on the left.</summary>
    Gutter,

    /// <summary><c>alt-gutter</c>: the gutter of every other line.</summary>
    AltGutter,

    /// <summary><c>prompt</c>: the prompt.</summary>
    Prompt,

    /// <summary><c>input-bg</c>: the input section's background.</summary>
    InputBg,

    /// <summary><c>input-border</c>: the input section's border.</summary>
    InputBorder,

    /// <summary><c>input-label</c>: the input section's label.</summary>
    InputLabel,

    /// <summary><c>hl</c>: the matched text (fzf's <c>Match</c>).</summary>
    Highlight,

    /// <summary><c>current-fg</c>, <c>fg+</c>: the current line's text (fzf's <c>Current</c>).</summary>
    CurrentFg,

    /// <summary><c>current-hl</c>, <c>hl+</c>: the current line's matched text.</summary>
    CurrentHighlight,

    /// <summary><c>spinner</c>: the loading spinner.</summary>
    Spinner,

    /// <summary><c>info</c>: the match counter.</summary>
    Info,

    /// <summary><c>pointer</c>: the pointer to the current line.</summary>
    Pointer,

    /// <summary><c>marker</c>: the marker of selected lines.</summary>
    Marker,

    /// <summary><c>header</c>, <c>header-fg</c>: the header's text.</summary>
    Header,

    /// <summary><c>header-bg</c>: the header's background.</summary>
    HeaderBg,

    /// <summary><c>header-border</c>: the header section's border.</summary>
    HeaderBorder,

    /// <summary><c>header-label</c>: the header section's label.</summary>
    HeaderLabel,

    /// <summary><c>footer</c>, <c>footer-fg</c>: the footer's text.</summary>
    Footer,

    /// <summary><c>footer-bg</c>: the footer's background.</summary>
    FooterBg,

    /// <summary><c>footer-border</c>: the footer section's border.</summary>
    FooterBorder,

    /// <summary><c>footer-label</c>: the footer section's label.</summary>
    FooterLabel,

    /// <summary><c>separator</c>: the line between the input and the list.</summary>
    Separator,

    /// <summary><c>scrollbar</c>: the list's scroll bar.</summary>
    Scrollbar,

    /// <summary><c>border</c>: the border around fzf.</summary>
    Border,

    /// <summary><c>preview-border</c>: the preview's border.</summary>
    PreviewBorder,

    /// <summary><c>preview-label</c>: the preview's label.</summary>
    PreviewLabel,

    /// <summary><c>preview-scrollbar</c>: the preview's scroll bar.</summary>
    PreviewScrollbar,

    /// <summary><c>label</c>: the border's label (fzf's <c>BorderLabel</c>).</summary>
    Label,

    /// <summary><c>list-label</c>: the list section's label.</summary>
    ListLabel,

    /// <summary><c>list-border</c>: the list section's border.</summary>
    ListBorder,

    /// <summary><c>gap-line</c>: the line drawn in a <c>--gap</c>.</summary>
    GapLine,
}
