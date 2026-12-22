using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// How the finder looks and moves, as the options set it and actions change it: a changed copy put in
/// <see cref="FzfFinderDisplay.Look"/> is laid out and drawn next.
/// </summary>
/// <param name="Layout">The sections and their sizes.</param>
/// <param name="Styles">The styles.</param>
/// <param name="List">How the list is drawn.</param>
/// <param name="Movement">How the cursor moves through it.</param>
internal sealed record FzfFinderLook(FzfLayoutSettings Layout, FzfStyles Styles, FzfAdvancedListSettings List, FzfMovementSettings Movement)
{
    /// <summary>Gets the prompt and ghost text.</summary>
    public FzfInputSettings Input { get; init; } = FzfInputSettings.Default;

    /// <summary>Gets the counter's style.</summary>
    public FzfInfoSettings Info { get; init; } = FzfInfoSettings.Default;

    /// <summary>Gets the input, header and footer sections' labels.</summary>
    public FzfSectionBorderSettings SectionBorders { get; init; } = FzfSectionBorderSettings.Default;

    /// <summary>Gets the label on the border around the finder (<c>--border-label</c>).</summary>
    public FzfSectionLabel BorderLabel { get; init; } = FzfSectionLabel.None;

    /// <summary>Gets the label on the list's border (<c>--list-label</c>).</summary>
    public FzfSectionLabel ListLabel { get; init; } = FzfSectionLabel.None;

    /// <summary>Gets the <c>--header</c> lines.</summary>
    public IReadOnlyList<string> Header { get; init; } = [];

    /// <summary>Gets the <c>--footer</c> lines.</summary>
    public IReadOnlyList<string> Footer { get; init; } = [];

    /// <summary>The look the options give.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="request">The finder's request: its environment, platform and terminal's colours.</param>
    /// <returns>The look.</returns>
    public static FzfFinderLook From(FzfOptions options, FzfFinderRequest request)
    {
        FzfLayoutSettings layout = FzfLayoutSettings.From(options, request.IsWindows ? FzfBorderStyles.WindowsDefault : FzfBorderStyles.UnixDefault);
        FzfTheme theme = FzfTheme.From(options, request.ReadEnvironmentVariable);
        FzfStyles styles = FzfStyles.Resolve(theme, request.Terminal.ColourDepth, StyleSettingsOf(options, layout.Borders));
        FzfAdvancedListSettings list = FzfAdvancedListSettings.From(options, request.ReadEnvironmentVariable);
        return new FzfFinderLook(layout, styles, list, MovementOf(options, layout, list))
        {
            Input = FzfInputSettings.From(options),
            Info = FzfInfoSettings.From(options),
            SectionBorders = FzfSectionBorderSettings.From(options),
            BorderLabel = LabelOf(options, "border-label"),
            ListLabel = LabelOf(options, "list-label"),
            Header = FzfSectionLines.Of(FzfInteractiveOptions.ValueOf(options, "header", "no-header")),
            Footer = FzfSectionLines.Of(FzfInteractiveOptions.ValueOf(options, "footer", "no-footer")),
        };
    }

    private static FzfMovementSettings MovementOf(FzfOptions options, FzfLayoutSettings layout, FzfAdvancedListSettings list) => new()
    {
        Cycle = FzfInteractiveOptions.IsOn(options, "cycle", "no-cycle", defaultValue: false),
        Layout = layout.Layout,
        ScrollOff = FzfInteractiveOptions.NumberOf(options, "scroll-off", new FzfMovementSettings().ScrollOff),
        JumpLabels = list.JumpLabels,
    };

    // As fzf's NewTerminal passes them to InitTheme: an inline section only counts when the list has the borders to hold it.
    private static FzfStyleSettings StyleSettingsOf(FzfOptions options, FzfBorderStyles borders)
    {
        bool holdsInline = borders.List.HasTop() && borders.List.HasBottom();
        return FzfStyleSettings.From(options) with
        {
            HasInputWindow = IsVisible(borders.Input),
            HasHeaderWindow = IsVisible(borders.Header) || IsVisible(borders.HeaderLines),
            HeaderInline = holdsInline && (borders.Header == FzfBorderStyle.Inline || borders.HeaderLines == FzfBorderStyle.Inline),
            FooterInline = holdsInline && borders.Footer == FzfBorderStyle.Inline,
        };
    }

    private static bool IsVisible(FzfBorderStyle style) => style is not (FzfBorderStyle.Undefined or FzfBorderStyle.None);

    private static FzfSectionLabel LabelOf(FzfOptions options, string name) => new(
        options.InteractiveSettings.GetValueOrDefault(name) ?? string.Empty,
        FzfLabelPosition.Parse(options.InteractiveSettings.GetValueOrDefault(name + "-pos")));
}
