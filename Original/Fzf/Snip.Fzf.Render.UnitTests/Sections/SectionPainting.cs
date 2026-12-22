using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Paints fzf's sections for the section tests, as the finder composes them: fzf's options parsed, the dark 256-colour
/// theme, the layout computed, then the borders, input, info line, header and footer.
/// </summary>
/// <param name="columns">The screen's columns.</param>
/// <param name="rows">The screen's rows.</param>
/// <param name="arguments">fzf's options.</param>
internal sealed class SectionPainting(int columns, int rows, params string[] arguments)
{
    private readonly FzfOptions options = FzfStylesMeasured.OptionsOf(arguments);

    /// <summary>The query and cursor drawn.</summary>
    public FzfInputView Input { get; init; } = new(string.Empty, 0);

    /// <summary>What the info line shows; its inline column is filled in from the input.</summary>
    public FzfInfoView Info { get; init; } = new(0, 0);

    /// <summary>The items kept as header lines.</summary>
    public IReadOnlyList<FzfListItem> HeaderLines { get; init; } = [];

    /// <summary>The time since the Unix epoch the spinner is drawn at.</summary>
    public TimeSpan Time { get; init; }

    /// <summary>The layout the options give.</summary>
    public FzfScreenLayout Layout => FzfScreenLayout.Compute(new TerminalSize(columns, rows), FzfLayoutSettings.From(options, FzfBorderStyles.UnixDefault));

    /// <summary>Paints every section.</summary>
    /// <returns>The frame, and what the input painter gave back.</returns>
    public (ScreenFrame Frame, FzfPaintedInput Input) Paint()
    {
        FzfScreenLayout layout = Layout;
        FzfListSettings list = FzfListSettings.From(options, _ => null);
        FzfStyles styles = FzfStyles.Resolve(FzfTheme.From(options, _ => null), TerminalColourDepth.Extended256, StyleSettingsOf(layout));
        ScreenFrame frame = new(new TerminalSize(columns, rows));
        new FzfSectionBorderPainter(FzfSectionBorderSettings.From(options), list, styles).Paint(frame, layout);
        FzfPaintedInput input = new FzfInputPainter(FzfInputSettings.From(options), list, styles).Paint(frame, layout, Input);
        new FzfInfoPainter(FzfInfoSettings.From(options), list, styles, new FixedTime(Time)).Paint(frame, layout, Info with { InputEndColumn = input.EndColumn });
        FzfHeaderView header = new(FzfSectionLines.Of(options.InteractiveSettings.GetValueOrDefault("header")), HeaderLines);
        new FzfHeaderPainter(list, styles).Paint(frame, layout, header);
        new FzfFooterPainter(list, styles).Paint(frame, layout, FzfSectionLines.Of(options.InteractiveSettings.GetValueOrDefault("footer")));
        return (frame, input);
    }

    /// <summary>The rows of the painted frame, without the blanks at their ends.</summary>
    /// <returns>Each row's text.</returns>
    public string[] PaintRows()
    {
        ScreenFrame frame = Paint().Frame;
        return [.. Enumerable.Range(0, rows).Select(row => frame.RowText(row).TrimEnd())];
    }

    private FzfStyleSettings StyleSettingsOf(FzfScreenLayout layout) => FzfStyleSettings.From(options) with
    {
        HasInputWindow = layout.Input is { Border: not FzfBorderStyle.None },
        HasHeaderWindow = layout.Header is { Border: not FzfBorderStyle.None } || layout.HeaderLines is { Border: not FzfBorderStyle.None },
    };

    private sealed class FixedTime(TimeSpan sinceEpoch) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch + sinceEpoch;
    }
}
