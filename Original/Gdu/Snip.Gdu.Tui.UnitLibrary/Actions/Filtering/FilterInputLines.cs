using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Filtering;

/// <summary>
/// The input lines of the open filters, at the left of the footer. While one is typed into it takes every key; Enter and
/// Tab give the keys back to the listing with the filter in force, Escape closes the line. Tab in the listing goes back.
/// </summary>
/// <param name="browser">What is filtered. It closes the filters itself when it lists another directory.</param>
/// <param name="useColours">Whether the UI is in colour.</param>
/// <param name="tableHasFocus">Whether the table takes the keys a click took from a line.</param>
internal sealed class FilterInputLines(DirectoryBrowser browser, bool useColours, Func<bool> tableHasFocus) : IPage
{
    private static readonly CellStyle LabelStyle = new(TerminalColour.Palette(11), TerminalColour.Palette(0));

    private readonly Dictionary<ListingFilterKind, TextField> fields = [];
    private readonly CellStyle fieldStyle = useColours
        ? new CellStyle(TerminalColour.Palette(15), TerminalColour.Palette(12))
        : new CellStyle(TerminalColour.Rgb(0xFFFFFF), TerminalColour.Rgb(0x646464));

    private ListingFilterKind? typedInto;
    private bool isLeft;

    /// <summary>Gives the keys to a filter's line, opened empty when it is not there.</summary>
    /// <param name="kind">Which filter.</param>
    public void TypeInto(ListingFilterKind kind)
    {
        if (browser.Filters[kind] is null)
        {
            fields[kind] = new TextField(string.Empty);
            browser.OpenFilter(kind);
        }

        typedInto = kind;
        isLeft = false;
    }

    /// <summary>Gives the keys to the line clicked, when there is one at a column of the footer.</summary>
    /// <param name="column">The column.</param>
    /// <param name="columns">The screen's width.</param>
    /// <returns>Whether a line is there.</returns>
    public bool TakeClick(int column, int columns)
    {
        int end = 0;
        foreach ((ListingFilterKind kind, int width) in browser.Filters.Open.Zip(FooterLayout.InputWidths(columns, browser.Filters.Open.Count)))
        {
            end += width;
            if (column < end)
            {
                TypeInto(kind);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Takes the keys from the line typed into, as a click elsewhere does in gdu. Until a line is clicked again, the keys do
    /// no more than move in the table and open its selected row, and nothing once the click was outside the table.
    /// </summary>
    public void LoseKeys() => isLeft = typedInto is not null;

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        int column = 0;
        foreach ((ListingFilterKind kind, int width) in browser.Filters.Open.Zip(FooterLayout.InputWidths(screen.Columns, browser.Filters.Open.Count)))
        {
            StyledText label = new StyledText().Append($"{kind}: ", LabelStyle);
            screen.Put(screen.Rows - 1, column, label, width);
            fields[kind].Draw(screen, screen.Rows - 1, column + label.Width, width - label.Width, fieldStyle, kind == typedInto && !isLeft);
            column += width;
        }
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        // Listing another directory, which a click allows while a line is typed into, closes the lines.
        if (typedInto is ListingFilterKind kind && browser.Filters[kind] is not null)
        {
            PressWhileTyping(kind, key);
            return true;
        }

        if (key.Kind != KeyKind.Tab || browser.Filters.Open.Count == 0)
        {
            return false;
        }

        TypeInto(browser.Filters.Open.First());
        return true;
    }

    // A click may have taken the keys from the line.
    private void PressWhileTyping(ListingFilterKind kind, KeyPress key)
    {
        if (!isLeft)
        {
            PressIn(kind, key);
        }
        else if (tableHasFocus())
        {
            PressInTable(key);
        }
    }

    private void PressInTable(KeyPress key)
    {
        if (key.Kind == KeyKind.Enter)
        {
            browser.OpenSelected();
        }
        else
        {
            browser.Move(MovementKeys.Of(key));
        }
    }

    private void PressIn(ListingFilterKind kind, KeyPress key)
    {
        switch (key.Kind)
        {
            case KeyKind.Enter or KeyKind.Tab or KeyKind.BackTab:
                typedInto = null;
                break;
            case KeyKind.Escape:
                typedInto = null;
                browser.CloseFilter(kind);
                break;
            default:
                Edit(kind, key);
                break;
        }
    }

    // A key that leaves the text as it is leaves the selected row too.
    private void Edit(ListingFilterKind kind, KeyPress key)
    {
        TextField field = fields[kind];
        field.Press(key);
        if (field.Text != browser.Filters[kind])
        {
            browser.Filter(kind, field.Text);
        }
    }
}
