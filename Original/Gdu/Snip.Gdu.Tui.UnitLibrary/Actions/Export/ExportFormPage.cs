using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>
/// gdu's export dialog, a tview <c>Form</c> with a file name field and an <c>Export</c> button. Tab and Shift+Tab move
/// between the two, Enter in the field moves to the button, Enter on the button exports, and Escape closes it. It takes every key.
/// </summary>
/// <param name="theme">The colours.</param>
/// <param name="onExport">Given the file name when the button is pressed.</param>
/// <param name="onClosed">Called for Escape.</param>
internal sealed class ExportFormPage(TuiTheme theme, Action<string> onExport, Action onClosed) : IPage
{
    /// <summary>The dialog's title.</summary>
    public const string Title = " Export data to JSON ";

    /// <summary>The width of gdu's boxes of the export.</summary>
    public const int Width = 50;

    private const int Height = 7;
    private const int FieldWidth = 30;
    private const string Label = "File name ";
    private const string Button = "  Export  ";

    private static readonly TerminalColour LabelColour = TerminalColour.Palette(11);
    private static readonly TerminalColour White = TerminalColour.Palette(15);

    private readonly TextField name = new("export.json");
    private bool isOnButton;

    /// <summary>An area of the given size in the middle of the screen, or as much of it as the screen has.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="rows">The height wanted.</param>
    public static ScreenArea Middle(ScreenBuffer screen, int rows)
    {
        int height = Math.Min(rows, screen.Rows);
        int width = Math.Min(Width, screen.Columns);
        return new ScreenArea((screen.Rows - height) / 2, (screen.Columns - width) / 2, height, width);
    }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        ScreenArea area = Middle(screen, Height);
        BoxFrame.Draw(screen, area, theme.Box, theme.Box, hasFocus: true);
        BoxFrame.DrawTitle(screen, area, Title, theme.BoxTitle);
        TerminalColour accent = theme.DialogBorder.Background;
        int left = area.Column + 2;
        screen.Put(area.Row + 2, left, new StyledText().Append(Label, new CellStyle(LabelColour, theme.Box.Background)), Label.Length);
        name.Draw(screen, area.Row + 2, left + Label.Length, Math.Min(FieldWidth, area.Columns - Label.Length - 4), new CellStyle(White, accent), !isOnButton);
        CellStyle button = isOnButton ? new CellStyle(accent, White) : new CellStyle(White, accent);
        screen.Put(area.Row + 4, area.Column + ((area.Columns - Button.Length) / 2), new StyledText().Append(Button, button), Button.Length);
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        switch (key.Kind)
        {
            case KeyKind.Escape:
                onClosed();
                break;
            case KeyKind.Tab or KeyKind.BackTab:
                isOnButton = !isOnButton;
                break;
            case KeyKind.Enter:
                PressEnter();
                break;
            default:
                Type(key);
                break;
        }

        return true;
    }

    private void PressEnter()
    {
        if (isOnButton)
        {
            onExport(name.Text);
        }
        else
        {
            isOnButton = true;
        }
    }

    private void Type(KeyPress key)
    {
        if (!isOnButton)
        {
            name.Press(key);
        }
    }
}
