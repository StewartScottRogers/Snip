using Snip.Gdu.Tui.Actions;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>The help, which <c>?</c>, q and Escape close. Q still quits.</summary>
/// <param name="theme">The colours.</param>
/// <param name="options">The options, which may disable keys.</param>
/// <param name="onClosed">Called when a key closes it.</param>
internal sealed class HelpBox(TuiTheme theme, GduTuiOptions options, Action onClosed) : IPage
{
    private readonly ScrollBox text = new(theme, " gdu help ", [.. HelpLines.All.Select(line => new StyledText()
        .Append(line.Keys, theme.HelpKey)
        .Append(line.Description + line.Mark(options), theme.BoxText))]);

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen) => text.Draw(screen);

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        if (key.Kind == KeyKind.Interrupt || key.Character == 'Q')
        {
            return false;
        }

        if (IsClosing(key))
        {
            onClosed();
            return true;
        }

        return text.Press(key);
    }

    private static bool IsClosing(KeyPress key) => key.Kind == KeyKind.Escape || key.Character is 'q' or '?';
}
