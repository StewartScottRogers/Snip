using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>gdu 6.0.0's colours, measured from the pinned binary, with and without <c>-c</c>.</summary>
/// <param name="useColours">Whether the UI is in colour.</param>
internal sealed class TuiTheme(bool useColours)
{
    private static readonly TerminalColour Black = TerminalColour.Palette(0);
    private static readonly TerminalColour Green = TerminalColour.Palette(2);
    private static readonly TerminalColour Grey = TerminalColour.Palette(8);
    private static readonly TerminalColour Red = TerminalColour.Palette(9);
    private static readonly TerminalColour Yellow = TerminalColour.Palette(11);
    private static readonly TerminalColour Blue = TerminalColour.Palette(12);
    private static readonly TerminalColour Aqua = TerminalColour.Palette(14);
    private static readonly TerminalColour White = TerminalColour.Palette(15);
    private static readonly TerminalColour BarBackground = TerminalColour.Rgb(0x2479D0);

    /// <summary>Gets the header's style, and the footer's where it has no text.</summary>
    public CellStyle Bar { get; } = new(TerminalColour.Rgb(0x000000), BarBackground);

    /// <summary>Gets the footer's text.</summary>
    public CellStyle FooterText { get; } = Choose<CellStyle>(useColours, new(TerminalColour.Rgb(0x000000), BarBackground), new(Black, White));

    /// <summary>Gets the footer's numbers.</summary>
    public CellStyle FooterNumber { get; } = Choose<CellStyle>(useColours, new(TerminalColour.Rgb(0xFFFFFF), BarBackground, IsBold: true), new(Black, White, IsBold: true));

    /// <summary>Gets bold text in the terminal's own colours: the path, the bars, a file's name.</summary>
    public CellStyle Strong { get; } = new(default, IsBold: true);

    /// <summary>Gets a listed item's numbers.</summary>
    public CellStyle RowNumber { get; } = new(Choose(useColours, TerminalColour.Rgb(0xE67100), default), IsBold: true);

    /// <summary>Gets a listed directory's name.</summary>
    public CellStyle DirectoryName { get; } = new(Choose(useColours, TerminalColour.Rgb(0x3498DB), default), IsBold: true);

    /// <summary>Gets a listed symbolic link's name when its target is shown.</summary>
    public CellStyle LinkName { get; } = new(Choose(useColours, Aqua, default), IsBold: true);

    /// <summary>Gets the text of an ignored row.</summary>
    public CellStyle IgnoredRow { get; } = new(Yellow);

    /// <summary>Gets the text of a marked row and all of its background, the same with and without colours.</summary>
    public CellStyle MarkedRow { get; } = new(White, Blue);

    /// <summary>Gets the selected row.</summary>
    public CellStyle SelectedRow { get; } = new(White, Choose(useColours, Green, Grey), IsBold: true);

    /// <summary>Gets the inside and border of a text box.</summary>
    public CellStyle Box { get; } = new(default, Black);

    /// <summary>Gets a text box's title.</summary>
    public CellStyle BoxTitle { get; } = new(Choose(useColours, TerminalColour.Rgb(0x1BA1E3), White), Black);

    /// <summary>Gets a text box's text.</summary>
    public CellStyle BoxText { get; } = new(White, Black);

    /// <summary>Gets the keys the help names.</summary>
    public CellStyle HelpKey { get; } = Choose<CellStyle>(useColours, new(Red, Black), new(White, Black, IsBold: true));

    /// <summary>Gets the numbers of a scan's progress.</summary>
    public CellStyle ProgressNumber { get; } = new(Choose(useColours, Red, White), Black, IsBold: true);

    /// <summary>Gets a dialog's border.</summary>
    public CellStyle DialogBorder { get; } = new(default, Choose(useColours, Blue, TerminalColour.Rgb(0x969696)));

    /// <summary>Gets the background of a dialog that asks something.</summary>
    public TerminalColour QuestionBackground { get; } = Choose(useColours, Black, Grey);

    /// <summary>Gets the background of a dialog that tells of an error.</summary>
    public TerminalColour ErrorBackground { get; } = Choose(useColours, Blue, Grey);

    /// <summary>Gets a dialog's button.</summary>
    public CellStyle Button { get; } = new(White, Black);

    /// <summary>Gets the button Enter presses.</summary>
    public CellStyle ChosenButton { get; } = new(Black, White);

    /// <summary>A dialog's text.</summary>
    /// <param name="background">The dialog's background.</param>
    public static CellStyle DialogText(TerminalColour background) => new(White, background);

    private static T Choose<T>(bool useColours, T coloured, T plain) => useColours ? coloured : plain;
}
