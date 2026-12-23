using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Says what is being deleted, and keeps every key from the listing but q, Q and Ctrl+C.</summary>
/// <param name="theme">The colours.</param>
/// <param name="text">What is being done.</param>
internal sealed class DeletionProgressPage(TuiTheme theme, string text) : IPage
{
    private readonly ButtonDialog box = new(theme, theme.ErrorBackground, text, [], DeletionDialogs.DoNothing);

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen) => box.Draw(screen);

    /// <inheritdoc/>
    public bool Press(KeyPress key) => key.Kind != KeyKind.Interrupt && key.Character is not ('q' or 'Q');
}
