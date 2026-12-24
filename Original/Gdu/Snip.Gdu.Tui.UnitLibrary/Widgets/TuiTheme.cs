using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>
/// gdu 6.0.0's colours, measured from the pinned binary, with and without <c>-c</c>, and those the config file changes. Where gdu
/// writes a colour of the config file into a tview style tag, the tag is here (<see cref="TaggedText"/>).
/// </summary>
/// <param name="useColours">Whether the UI is in colour.</param>
/// <param name="colours">The colours the config file can change.</param>
internal sealed class TuiTheme(bool useColours, GduTuiColours colours)
{
    /// <summary>The tag of bold text in the colour the text has.</summary>
    public const string BoldTag = "[::b]";

    /// <summary>The tag that goes back to the colour at the start of the text.</summary>
    public const string PlainTag = "[-::]";

    private static readonly TerminalColour Black = TerminalColour.Palette(0);
    private static readonly TerminalColour Green = TerminalColour.Palette(2);
    private static readonly TerminalColour Grey = TerminalColour.Palette(8);
    private static readonly TerminalColour Red = TerminalColour.Palette(9);
    private static readonly TerminalColour Yellow = TerminalColour.Palette(11);
    private static readonly TerminalColour Blue = TerminalColour.Palette(12);
    private static readonly TerminalColour White = TerminalColour.Palette(15);

    /// <summary>Initializes a new instance of the <see cref="TuiTheme"/> class with gdu's own colours.</summary>
    /// <param name="useColours">Whether the UI is in colour.</param>
    public TuiTheme(bool useColours)
        : this(useColours, new GduTuiColours())
    {
    }

    /// <summary>Gets the header's style, the same with and without colours.</summary>
    public CellStyle Header { get; } = new(NamedColour.Find(colours.HeaderText), NamedColour.Find(colours.HeaderBackground));

    /// <summary>Gets the footer's style before its first tag and where it has no text, the same with and without colours.</summary>
    public CellStyle Footer { get; } = new(NamedColour.Find(colours.FooterText), NamedColour.Find(colours.FooterBackground));

    /// <summary>Gets the tag of the footer's text.</summary>
    public string FooterTextTag { get; } = Choose(useColours, $"[{colours.FooterText}:{colours.FooterBackground}:-]", "[black:white:-]");

    /// <summary>Gets the tag of the footer's numbers.</summary>
    public string FooterNumberTag { get; } = Choose(useColours, $"[{colours.FooterNumber}:{colours.FooterBackground}:b]", "[black:white:b]");

    /// <summary>Gets bold text in the terminal's own colours: the path, the bars, a file's name.</summary>
    public CellStyle Strong { get; } = new(default, IsBold: true);

    /// <summary>Gets the tag of a listed item's numbers.</summary>
    public string RowNumberTag { get; } = Choose(useColours, $"[{colours.RowNumber}::b]", BoldTag);

    /// <summary>Gets the tag of a listed directory's name.</summary>
    public string DirectoryNameTag { get; } = Choose(useColours, $"[{colours.DirectoryName}::b]", BoldTag);

    /// <summary>Gets the tag of a listed symbolic link's name when its target is shown.</summary>
    public string LinkNameTag { get; } = Choose(useColours, "[aqua::b]", string.Empty);

    /// <summary>Gets the text of a table of disks where no tag changes it.</summary>
    public CellStyle TableText { get; } = new(White);

    /// <summary>Gets the tag of a disk's name and mount point.</summary>
    public string DiskNameTag { get; } = Choose(useColours, "[#3498db:-:b]", "[white:-:b]");

    /// <summary>Gets the tag of what a disk has used.</summary>
    public string DiskUsedTag { get; } = Choose(useColours, "[#edb20a:-:b]", "[white:-:b]");

    /// <summary>Gets the part of a disk its scan has found.</summary>
    public CellStyle DiskProgress { get; } = new(Choose(useColours, Green, default));

    /// <summary>Gets the part of a disk its scan has not found yet.</summary>
    public CellStyle DiskProgressLeft { get; } = new(Grey);

    /// <summary>Gets the text of an ignored row.</summary>
    public CellStyle IgnoredRow { get; } = new(Yellow);

    /// <summary>Gets the text of a marked row and all of its background, the same with and without colours.</summary>
    public CellStyle MarkedRow { get; } = new(FindOr(colours.MarkedRowText, White), FindOr(colours.MarkedRowBackground, Blue));

    /// <summary>Gets the selected row.</summary>
    public CellStyle SelectedRow { get; } = Choose<CellStyle>(
        useColours,
        new(FindOr(colours.SelectedRowText, White), FindOr(colours.SelectedRowBackground, Green), IsBold: true),
        new(White, Grey, IsBold: true));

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

    private static TerminalColour FindOr(string name, TerminalColour colour) => name.Length == 0 ? colour : NamedColour.Find(name);

    private static T Choose<T>(bool useColours, T coloured, T plain) => useColours ? coloured : plain;
}
