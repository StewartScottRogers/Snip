using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>
/// A text with buttons in the middle of the screen, as tview's <c>Modal</c>: Tab and the arrows (and h and l) choose,
/// Enter presses, Escape closes. It takes every key.
/// </summary>
/// <param name="theme">The colours.</param>
/// <param name="background">The background inside the border.</param>
/// <param name="textLines">The text's lines, wrapped where they are too long.</param>
/// <param name="labels">The buttons, the first chosen at the start.</param>
/// <param name="onClosed">Given the index of the button pressed, or -1 for Escape.</param>
internal sealed class ButtonDialog(TuiTheme theme, TerminalColour background, IReadOnlyList<StyledText> textLines, IReadOnlyList<string> labels, Action<int> onClosed) : IPage
{
    private const int LabelPadding = 4;

    private int chosen;

    /// <summary>Initializes a new instance of the <see cref="ButtonDialog"/> class with text in a dialog's one style.</summary>
    /// <param name="theme">The colours.</param>
    /// <param name="background">The background inside the border.</param>
    /// <param name="text">The text, its lines separated by line feeds.</param>
    /// <param name="labels">The buttons, the first chosen at the start.</param>
    /// <param name="onClosed">Given the index of the button pressed, or -1 for Escape.</param>
    public ButtonDialog(TuiTheme theme, TerminalColour background, string text, IReadOnlyList<string> labels, Action<int> onClosed)
        : this(theme, background, LinesOf(text, background), labels, onClosed)
    {
    }

    /// <summary>A text's lines in a dialog's one style.</summary>
    /// <param name="text">The text, its lines separated by line feeds.</param>
    /// <param name="background">The dialog's background.</param>
    public static IReadOnlyList<StyledText> LinesOf(string text, TerminalColour background) =>
        [.. text.Split('\n').Select(line => new StyledText().Append(line, TuiTheme.DialogText(background)))];

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        int width = Math.Max(screen.Columns / 3, labels.Sum(label => label.Length + LabelPadding + 2) - 2);
        List<StyledText> lines = [.. textLines.SelectMany(line => line.Wrap(width))];
        int height = lines.Count + 6;
        ScreenArea area = new((screen.Rows - height) / 2, (screen.Columns - width - 4) / 2, height, width + 4);
        BoxFrame.Draw(screen, area, theme.DialogBorder, new CellStyle(default, background), hasFocus: true);
        ScreenArea inside = area.Inside(2);
        for (int index = 0; index < lines.Count; index++)
        {
            screen.Put(inside.Row + index, inside.Column + (width / 2) - (lines[index].Width / 2), lines[index], width);
        }

        DrawButtons(screen, inside.Row + lines.Count + 1, inside.Column, width);
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        switch (key)
        {
            case { Kind: KeyKind.Enter }:
                onClosed(chosen);
                break;
            case { Kind: KeyKind.Escape }:
                onClosed(-1);
                break;
            case { Kind: KeyKind.Tab or KeyKind.Right or KeyKind.Down } or { Character: 'l' }:
                chosen = (chosen + 1) % labels.Count;
                break;
            case { Kind: KeyKind.BackTab or KeyKind.Left or KeyKind.Up } or { Character: 'h' }:
                chosen = (chosen + labels.Count - 1) % labels.Count;
                break;
            default:
                break;
        }

        return true;
    }

    private void DrawButtons(ScreenBuffer screen, int row, int column, int width)
    {
        column += (width - labels.Sum(label => label.Length + LabelPadding + 1) + 1) / 2;
        for (int index = 0; index < labels.Count; index++)
        {
            StyledText button = new StyledText().Append($"  {labels[index]}  ", index == chosen ? theme.ChosenButton : theme.Button);
            screen.Put(row, column, button, button.Width);
            column += button.Width + 1;
        }
    }
}
