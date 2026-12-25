using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>Conditions on a screen of gdu's terminal UI, for <see cref="GduScreens"/> to wait for.</summary>
internal static class GduScreenText
{
    // In colour, and with --no-color.
    private static readonly TerminalColour[] SelectedRowBackgrounds = [TerminalColour.FromAnsi(2), TerminalColour.FromAnsi(8)];

    /// <summary>One row holds the text.</summary>
    /// <param name="text">The text.</param>
    public static Func<ScreenFrame, bool> Contains(string text) => screen => FindRow(screen, text) >= 0;

    /// <summary>No row holds the text.</summary>
    /// <param name="text">The text.</param>
    public static Func<ScreenFrame, bool> Lacks(string text) => screen => FindRow(screen, text) < 0;

    /// <summary>The row that holds the text is the selected one, in gdu's own colours or with --no-color.</summary>
    /// <param name="text">A text in one row only.</param>
    public static Func<ScreenFrame, bool> Selects(string text) => screen =>
        FindRow(screen, text) is int row and >= 0 && SelectedRowBackgrounds.Contains(screen[row, screen.RowText(row).IndexOf(text, StringComparison.Ordinal)].Style.Background);

    /// <summary>The first text stands in a higher row than the second.</summary>
    /// <param name="upper">The first text.</param>
    /// <param name="lower">The second text.</param>
    public static Func<ScreenFrame, bool> Orders(string upper, string lower) => screen =>
        FindRow(screen, upper) is int first and >= 0 && FindRow(screen, lower) > first;

    private static int FindRow(ScreenFrame screen, string text) =>
        Enumerable.Range(0, screen.Size.Rows).FirstOrDefault(row => screen.RowText(row).Contains(text, StringComparison.Ordinal), -1);
}
