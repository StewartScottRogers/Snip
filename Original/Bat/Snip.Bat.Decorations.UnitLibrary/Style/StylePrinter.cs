using System.Globalization;
using System.Text;

namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Draws bat 0.27.0's decorations around one input, in the colours it is given: the header, the numbered and
/// wrapped lines, the snip line between ranges and the footer. One printer serves one input, as in bat.
/// </summary>
public sealed class StylePrinter
{
    private const int LineNumberColumns = 4;
    private const int ColumnsLeftForText = 5;
    private const string HorizontalLine = "─";

    private readonly StyleSettings settings;
    private readonly InputDescription input;
    private readonly ILineChangeMarkers? changeMarkers;
    private readonly DecorationColours colours;
    private readonly TextWriter output;
    private readonly bool showsNumbers;
    private readonly bool showsBorder;
    private readonly int panelWidth;

    /// <summary>
    /// Lays out the panel for one input. The panel (numbers, changes, border) is left out when the
    /// terminal is too narrow to leave 5 columns of text beside it.
    /// </summary>
    /// <param name="settings">The style components, width and wrapping.</param>
    /// <param name="input">The input's name, size and content kind.</param>
    /// <param name="changeMarkers">The input's Git change markers, or <see langword="null"/> to leave the <c>changes</c> column out.</param>
    /// <param name="colours">The decorations' colours.</param>
    /// <param name="output">Where the decorated text goes (standard output).</param>
    public StylePrinter(StyleSettings settings, InputDescription input, ILineChangeMarkers? changeMarkers, DecorationColours colours, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(colours);
        ArgumentNullException.ThrowIfNull(output);
        this.settings = settings;
        this.input = input;
        this.colours = colours;
        this.output = output;
        bool numbers = Has(StyleComponent.LineNumbers);
        ILineChangeMarkers? markers = Has(StyleComponent.Changes) ? changeMarkers : null;
        int width = PanelWidth(numbers, markers is not null);
        bool border = Has(StyleComponent.Grid) && width > 0;
        bool fits = settings.TerminalWidth >= width + (border ? 2 : 0) + ColumnsLeftForText;
        showsNumbers = numbers && fits;
        this.changeMarkers = fits ? markers : null;
        showsBorder = border && fits;
        panelWidth = fits ? width : 0;
    }

    private static int PanelWidth(bool numbers, bool changes)
    {
        int numberColumns = numbers ? LineNumberColumns + 1 : 0;
        int changeColumns = changes ? 2 : 0;
        return numberColumns + changeColumns;
    }

    /// <summary>
    /// Writes the header: the rule between files, the grid's top line and the <c>File:</c> and
    /// <c>Size:</c> lines, or bat's binary warning when there is no header and the content is not shown.
    /// An empty input without a header gets nothing.
    /// </summary>
    /// <param name="isFirstInput">Whether this is the first input, which has no rule or blank line before it.</param>
    public void WriteHeader(bool isFirstInput)
    {
        bool header = HasHeader();
        if (input.Content == ContentKind.Empty && !header)
        {
            return;
        }

        if (!isFirstInput && Has(StyleComponent.Rule))
        {
            WriteTerminalLine();
        }

        Action write = header ? () => WriteHeaderLines(isFirstInput) : WriteHeaderless;
        write();
    }

    private bool HasHeader() => (settings.Components & (StyleComponent.HeaderFilename | StyleComponent.HeaderFilesize)) != StyleComponent.None;

    /// <summary>
    /// Writes one line of the input with its panel, wrapped as the settings say. A binary input's lines
    /// are not written unless <c>-A</c> is on.
    /// </summary>
    /// <param name="lineNumber">The number to show, or <see langword="null"/> for a line <c>-b</c> leaves unnumbered.</param>
    /// <param name="line">The line, tabs already expanded, with or without its terminator.</param>
    public void WriteLine(int? lineNumber, StyledLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (input.Content == ContentKind.Binary && !settings.ShowNonprintable)
        {
            return;
        }

        int textWidth = settings.TerminalWidth;
        List<string> continuation = [];
        foreach ((string text, int width, string blank) in LineDecorations(lineNumber))
        {
            output.Write(text);
            output.Write(' ');
            textWidth -= width + 1;
            continuation.Add(blank);
        }

        string continuationPanel = continuation.Count == 0 ? string.Empty : string.Join(' ', continuation) + " ";
        WriteLineText(line, new LineWrapper(output, textWidth, continuationPanel));
    }

    /// <summary>
    /// Writes the <c>8&lt;</c> line bat draws between two line ranges that do not touch.
    /// </summary>
    public void WriteSnip()
    {
        string panel = FakePanel(" ...");
        int panelCount = panel.Length;
        const string Title = "8<";
        string left = Repeat("─ ", (settings.TerminalWidth - panelCount - (Title.Length / 2)) / 4);
        string right = Repeat(" ─", (settings.TerminalWidth - panelCount - left.Length - Title.Length) / 2);
        output.Write(colours.PaintGutter(panel + left + Title + right) + "\n");
    }

    /// <summary>
    /// Writes the grid's bottom line after a text input (or any input with <c>-A</c>).
    /// </summary>
    public void WriteFooter()
    {
        if (Has(StyleComponent.Grid) && FramesContent())
        {
            WriteHorizontalLine('┴');
        }
    }

    private void WriteHeaderLines(bool isFirstInput)
    {
        WriteHeaderTop(isFirstInput);
        if (Has(StyleComponent.HeaderFilename))
        {
            WriteHeaderComponent(FilenameText());
        }

        if (Has(StyleComponent.HeaderFilesize))
        {
            WriteHeaderComponent("Size: " + colours.PaintHeaderValue(SizeText()));
        }

        if (Has(StyleComponent.Grid))
        {
            WriteHorizontalLine(FramesContent() ? '┼' : '┴');
        }
    }

    private void WriteHeaderTop(bool isFirstInput)
    {
        if (Has(StyleComponent.Grid))
        {
            WriteHorizontalLine('┬');
        }
        else if (!isFirstInput && !Has(StyleComponent.Rule))
        {
            output.Write('\n');
        }
    }

    private string SizeText() => input.Size is long size ? ByteSizeText.Format(size) : "-";

    private void WriteHeaderless()
    {
        if (input.Content == ContentKind.Binary && !settings.ShowNonprintable)
        {
            output.Write($"\u001b[33m[bat warning]\u001b[0m: Binary content from {input.Summary} will not be printed to the terminal (but will be present if the output of 'bat' is piped). You can use 'bat -A' to show the binary file contents.\n");
        }
        else if (Has(StyleComponent.Grid))
        {
            WriteHorizontalLine('┬');
        }
    }

    private string FilenameText()
    {
        string mark = input.Content switch
        {
            ContentKind.Binary => "   <BINARY>",
            ContentKind.Utf16LittleEndian => "   <UTF-16LE>",
            ContentKind.Utf16BigEndian => "   <UTF-16BE>",
            ContentKind.Empty => "   <EMPTY>",
            _ => string.Empty,
        };
        string kind = input.Kind is null ? string.Empty : input.Kind + ": ";
        return kind + colours.PaintHeaderValue(input.Title) + mark;
    }

    // bat breaks the text with its escape sequences in it, so in colour they count towards the width.
    private void WriteHeaderComponent(string text)
    {
        string border = panelWidth > 0 ? "│ " : string.Empty;
        string indent = new(' ', panelWidth);
        int width = settings.TerminalWidth - panelWidth;
        if (Has(StyleComponent.Grid))
        {
            indent += colours.PaintGutter(border);
            width -= border.Length;
        }

        foreach (string[] part in WordWrapBreaks.Graphemes(text).Chunk(width))
        {
            output.Write(indent + string.Concat(part) + "\n");
        }
    }

    private IEnumerable<(string Text, int Width, string Blank)> LineDecorations(int? lineNumber)
    {
        if (showsNumbers)
        {
            yield return NumberDecoration(lineNumber);
        }

        if (changeMarkers is not null)
        {
            yield return (changeMarkers.MarkerFor(lineNumber ?? 0), 1, " ");
        }

        if (showsBorder)
        {
            string border = colours.PaintGutter("│");
            yield return (border, 1, border);
        }
    }

    private (string Text, int Width, string Blank) NumberDecoration(int? lineNumber)
    {
        string number = lineNumber?.ToString(CultureInfo.InvariantCulture).PadLeft(LineNumberColumns) ?? new string(' ', LineNumberColumns);
        int blankWidth = number.Length > LineNumberColumns ? LineNumberColumns + 1 : LineNumberColumns;
        return (colours.PaintGutter(number), number.Length, colours.PaintGutter(new string(' ', blankWidth)));
    }

    // With no component drawn, an unbroken line keeps its missing line feed.
    private void WriteLineText(StyledLine line, LineWrapper wrapper)
    {
        switch (settings.Wrapping)
        {
            case WrappingMode.Never:
                wrapper.WriteUnbroken(line);
                output.Write(line.EndsWithLineFeed || settings.Components == StyleComponent.None ? string.Empty : "\n");
                break;
            case WrappingMode.Word:
                wrapper.WriteByWord(line);
                break;
            default:
                wrapper.WriteByCharacter(line);
                break;
        }
    }

    private string FakePanel(string text)
    {
        if (panelWidth == 0)
        {
            return string.Empty;
        }

        string filled = text[..Math.Min(text.Length, panelWidth - 1)].PadRight(panelWidth - 1);
        return Has(StyleComponent.Grid) ? filled + " │ " : filled;
    }

    private void WriteHorizontalLine(char gridCharacter)
    {
        if (panelWidth == 0)
        {
            WriteTerminalLine();
            return;
        }

        output.Write(colours.PaintGutter(Repeat(HorizontalLine, panelWidth) + gridCharacter + Repeat(HorizontalLine, settings.TerminalWidth - panelWidth - 1)) + "\n");
    }

    private void WriteTerminalLine() => output.Write(colours.PaintGutter(Repeat(HorizontalLine, settings.TerminalWidth)) + "\n");

    private bool FramesContent() =>
        settings.ShowNonprintable || input.Content is ContentKind.Text or ContentKind.Utf16LittleEndian or ContentKind.Utf16BigEndian;

    private bool Has(StyleComponent component) => settings.Components.HasFlag(component);

    private static string Repeat(string text, int count) => new StringBuilder().Insert(0, text, Math.Max(count, 0)).ToString();
}
