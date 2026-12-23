using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// Where each section of fzf's screen goes, as fzf 0.76.0's <c>Terminal.resizeWindows</c> places them on its first
/// frame. A section without a window of its own is null; its lines are then drawn inside the list's content
/// (<see cref="InputLinesInList"/>, <see cref="HeaderLinesInList"/>).
/// </summary>
/// <param name="Border">The border around the finder (<c>--border</c>), its content inside margin, border and padding; null without one.</param>
/// <param name="List">The list: its border window (<c>--list-border</c>) and the list window inside it.</param>
/// <param name="Input">The prompt and counter, when they have a window of their own.</param>
/// <param name="Header">The <c>--header</c> text, when it has a window of its own.</param>
/// <param name="HeaderLines">The <c>--header-lines</c>, when they have a window of their own.</param>
/// <param name="Footer">The <c>--footer</c> text, when there is one.</param>
/// <param name="Preview">The preview window, when it is shown.</param>
/// <param name="ActivePreview">The preview layout in effect: the one asked for, or the alternative its threshold chose.</param>
/// <param name="InputLines">The lines the input takes: 2 with the counter on its own line, 1 without, 0 with <c>--no-input</c>.</param>
public sealed record FzfScreenLayout(
    FzfSection? Border,
    FzfSection List,
    FzfSection? Input,
    FzfSection? Header,
    FzfSection? HeaderLines,
    FzfSection? Footer,
    FzfSection? Preview,
    FzfPreviewWindowSpec ActivePreview,
    int InputLines)
{
    /// <summary>fzf's <c>visibleInputLinesInList</c>: the input's lines drawn inside the list window, when it has no window of its own.</summary>
    public int InputLinesInList => Input is null ? InputLines : 0;

    /// <summary>fzf's <c>visibleHeaderLinesInList</c>: the header's lines drawn inside the list window, when neither header part has a window of its own.</summary>
    public int HeaderLinesInList { get; init; }

    /// <summary>The rectangle inside the margin, the border around the finder and the padding, which holds every section: fzf's <c>FZF_LINES</c> and <c>FZF_COLUMNS</c>.</summary>
    public FzfRectangle Area { get; init; }

    /// <summary>Whether the separator is drawn beside the counter: one is given, or fzf's default is not made redundant by a border facing the input (<c>separatorLength</c>).</summary>
    public bool HasSeparator { get; init; }

    /// <summary>
    /// The columns text leaves free at the right for the scroll bar, 0 or 1 (fzf's <c>barCol</c>): 1 with a scroll bar, a
    /// right side on the list's border or the border around the finder, or a preview on the right.
    /// </summary>
    public int ScrollbarColumns { get; init; }

    /// <summary>The <c>inline</c> sections, those above the list before those below it, each stack from the list's border line toward the list.</summary>
    internal IReadOnlyList<FzfInlineSection> InlineSections { get; init; } = [];

    /// <summary>
    /// Lays out fzf's sections on <paramref name="screen"/>: the terminal, or the rows <see cref="FzfFinderHeight"/>
    /// gives <c>--height</c>.
    /// </summary>
    /// <param name="screen">The columns and rows the finder has.</param>
    /// <param name="settings">The layout settings.</param>
    /// <returns>Each section's rectangles.</returns>
    public static FzfScreenLayout Compute(TerminalSize screen, FzfLayoutSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new FzfScreenLayoutBuilder(screen, new FzfLayoutRules(settings, FzfSectionShapes.Resolve(settings))).Build();
    }
}
