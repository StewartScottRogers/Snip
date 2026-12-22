using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Settings;

/// <summary>Starts finders with the settings, screen and mouse parts.</summary>
internal static class SettingsRun
{
    public static readonly string[] Lines = ["alpha one", "beta two", "gamma three", "delta four"];

    /// <summary>A finder over <see cref="Lines"/> on 40 columns by 10 rows.</summary>
    public static FinderRun Of(params string[] arguments) => Over(Lines, arguments);

    public static FinderRun Over(string[] lines, params string[] arguments) => FinderRun.With(Parts(), lines, arguments);

    /// <summary>A <c>--height</c> finder whose first row is the terminal's row <paramref name="top"/>.</summary>
    public static FinderRun OnLinesFrom(int top, params string[] arguments)
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(new FzfCursorPositionEvent(top, 0), new FzfCursorPositionEvent(top, 0), new FzfCursorPositionEvent(top, 0));
        return FinderRun.With(Parts(), Lines, arguments, terminal);
    }

    public static FzfFinderPart[] Parts() => [new FzfSettingsPart(), new FzfScreenPart(), new FzfMousePart()];

    /// <summary>Waits until the last rows of the screen are these, trailing blanks and the scroll bar left out.</summary>
    public static Task ShowsAsync(this FinderRun run, params string[] rows) => run.Terminal.SeesAsync(screen =>
        rows.SequenceEqual(Enumerable.Range(screen.Frame.Size.Rows - rows.Length, rows.Length).Select(row => screen.Frame.RowText(row).TrimEnd(' ', '│'))));

    public static FzfMouseEvent Mouse(int row, int column, bool isPressed = true, FzfMouseButton button = FzfMouseButton.Left) =>
        new(row, column, button, isPressed, false, FzfKeyModifiers.None);

    /// <summary>Presses and releases the left button.</summary>
    public static void Click(this FinderRun run, int row, int column) =>
        run.Terminal.Script.Enqueue(Mouse(row, column), Mouse(row, column, isPressed: false));
}
