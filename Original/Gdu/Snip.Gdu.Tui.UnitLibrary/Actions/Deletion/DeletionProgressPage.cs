using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Says which item is being deleted, and keeps every key from the listing but q, Q and Ctrl+C.</summary>
/// <param name="theme">The colours.</param>
/// <param name="acting">What is being done, before the name.</param>
/// <param name="progress">Tells the name.</param>
internal sealed class DeletionProgressPage(TuiTheme theme, string acting, DeletionProgress progress) : IPage
{
    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen) =>
        new ButtonDialog(theme, theme.ErrorBackground, $"{acting} {progress.CurrentName}...", [], DeletionDialogs.DoNothing).Draw(screen);

    /// <inheritdoc/>
    public bool Press(KeyPress key) => key.Kind != KeyKind.Interrupt && key.Character is not ('q' or 'Q');
}
