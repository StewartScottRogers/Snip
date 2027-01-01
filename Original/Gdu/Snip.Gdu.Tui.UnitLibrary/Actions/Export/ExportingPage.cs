using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>The box shown while the export is written. q, Q and Ctrl+C still end the UI, as in gdu; the other keys do nothing.</summary>
/// <param name="theme">The colours.</param>
internal sealed class ExportingPage(TuiTheme theme) : IPage
{
    private const int Height = 3;
    private const string Text = "Export in progress...";

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        ScreenArea area = ExportFormPage.Middle(screen, Height);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: true);
        BoxFrame.DrawTitle(screen, area, ExportFormPage.Title, theme.BoxTitle);
        int indent = Math.Max(0, (area.Columns - 2 - Text.Length) / 2);
        screen.Put(area.Row + 1, area.Column + 1 + indent, new StyledText().Append(Text, theme.BoxText), area.Columns - 2 - indent);
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key) => key.Character is not ('q' or 'Q');
}
