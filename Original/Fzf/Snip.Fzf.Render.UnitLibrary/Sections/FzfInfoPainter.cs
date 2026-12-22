using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws fzf 0.76.0's info line (<c>printInfoImpl</c> in <c>src/terminal.go</c>, MIT): the spinner, the match counter or
/// the output of <c>--info-command</c>, and the separator, on the line past the input or beside the query as
/// <c>--info</c> says. Under <c>--no-input</c> it draws nothing. Paint the input first: an inline counter shares its line.
/// </summary>
/// <param name="settings">The info style, spinner and separator.</param>
/// <param name="listSettings">The list options, whose layout, tab stop and ellipsis the info line shares.</param>
/// <param name="styles">The theme's styles.</param>
/// <param name="timeProvider">The clock that picks the spinner's frame.</param>
public sealed class FzfInfoPainter(FzfInfoSettings settings, FzfListSettings listSettings, FzfStyles styles, TimeProvider timeProvider)
{
    /// <summary>How long the spinner shows each frame; fzf redraws the info line this often while items are being read.</summary>
    public static readonly TimeSpan SpinnerInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>Draws the info line where <paramref name="layout"/> puts the input.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout, computed for the same <c>--info</c> and <c>--separator</c>.</param>
    /// <param name="view">What the info line shows.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout, FzfInfoView view)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(view);
        FzfSectionWindow window = FzfSectionWindow.Of(frame, layout, layout.Input, styles.Query, listSettings.Layout, styles);
        if (layout.InputLines == 0 || window.IsEmpty || window.Area.Width == 1)
        {
            return;
        }

        FzfLabelText separator = FzfLabelText.Parse(layout.HasSeparator ? settings.Separator : string.Empty, listSettings);
        new FzfInfoDrawing(window, separator, FzfInfoMessage.Of(view, listSettings), SpinnerOf(view), PrefixStyle(view), styles)
            .Draw(settings.Style, view.InputEndColumn, listSettings.Tabstop);
    }

    /// <summary>fzf colours an inline counter's prefix as the spinner while items are being read, since it stands in for one.</summary>
    private CellStyle PrefixStyle(FzfInfoView view) => view.IsReading ? styles.Spinner : styles.Prompt;

    private FzfInfoSpinner SpinnerOf(FzfInfoView view)
    {
        IReadOnlyList<string> frames = settings.SpinnerFrames;
        bool spins = view.IsReading && frames.Count > 0;
        long ticks = timeProvider.GetUtcNow().Ticks - DateTimeOffset.UnixEpoch.Ticks;
        return new FzfInfoSpinner(spins ? frames[(int)(ticks / SpinnerInterval.Ticks % frames.Count)] : null, settings.SpinnerWidth);
    }
}
