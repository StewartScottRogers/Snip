using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>An error with an ok button. As in gdu, the keys it has no use for still act on the listing below: q quits, s sorts.</summary>
/// <param name="theme">The colours.</param>
/// <param name="text">The error.</param>
/// <param name="onClosed">Called when Enter or Escape closes it.</param>
internal sealed class ErrorDialog(TuiTheme theme, string text, Action onClosed) : IPage
{
    private readonly ButtonDialog dialog = new(theme, theme.ErrorBackground, text, ["ok"], _ => onClosed());

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen) => dialog.Draw(screen);

    /// <inheritdoc/>
    public bool Press(KeyPress key) =>
        (key.Kind is KeyKind.Enter or KeyKind.Escape or KeyKind.Tab or KeyKind.BackTab && dialog.Press(key))
        || MovementKeys.Of(key) != Movement.None;
}
