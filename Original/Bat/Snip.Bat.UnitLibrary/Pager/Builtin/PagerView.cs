using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Pager.Builtin;

/// <summary>What the builtin pager shows and how keys change it, translated from minus 5.7.2: the default key bindings and Home and
/// End, which bat adds. The keys are in <see cref="PagerKeyBindings"/>.</summary>
/// <param name="prompt">The text at the bottom left: the program's name.</param>
internal sealed class PagerView(string prompt)
{
    // minus previews a search of two characters or more in a text of no more lines than this.
    private const int PreviewLineLimit = 5000;

    private readonly PagerDocument document = new();
    private readonly PagerSearch search = new();
    private readonly StringBuilder number = new();
    private PagerSearchPrompt? typing;

    /// <summary>Gets the terminal's columns.</summary>
    public int Columns { get; private set; } = 80;

    /// <summary>Gets the terminal's rows, the prompt's included.</summary>
    public int Height { get; private set; } = 24;

    /// <summary>Gets the index of the top row shown.</summary>
    public int Top { get; private set; }

    /// <summary>Gets the columns scrolled sideways.</summary>
    public int Left { get; private set; }

    /// <summary>Gets a value indicating whether the end is followed as text arrives.</summary>
    public bool Follows { get; private set; }

    /// <summary>Gets a value indicating whether the pager was left.</summary>
    public bool HasQuit { get; private set; }

    /// <summary>Gets the message shown in place of the prompt, or <see langword="null"/>.</summary>
    public string? Message { get; private set; }

    // The lowest top row: the last page is shown whole.
    private int LastTop => Math.Max(document.Rows.Count - (Height - 1), 0);

    /// <summary>Takes the terminal's size.</summary>
    /// <param name="columns">The columns.</param>
    /// <param name="height">The rows.</param>
    public void Resize(int columns, int height)
    {
        if (columns == Columns && height == Height)
        {
            return;
        }

        (Columns, Height) = (columns, height);
        number.Clear();
        Layout(document.HasLineNumbers, document.Wraps);
    }

    /// <summary>Adds text.</summary>
    /// <param name="text">The text.</param>
    public void Append(string text)
    {
        search.Update(document.Rows, document.Append(text));
        if (Follows && text.Length > 0)
        {
            ScrollTo(LastTop);
        }
    }

    /// <summary>Takes a key, at the search prompt when it is open.</summary>
    /// <param name="key">The key.</param>
    public void Press(PagerKey key)
    {
        if (typing is not null)
        {
            PressAtSearchPrompt(typing, key);
        }
        else if (IsDigit(key))
        {
            number.Append((char)key.Character.Value);
        }
        else
        {
            int? count = int.TryParse(number.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int typed) ? typed : null;
            number.Clear();
            PagerKeyBindings.Find(key)?.Invoke(this, count);
        }
    }

    private static bool IsDigit(PagerKey key) =>
        key.Code == PagerKeyCode.Character && key.Character.Value is >= '0' and <= '9';

    /// <summary>Leaves the pager.</summary>
    public void Quit() => HasQuit = true;

    /// <summary>Moves by rows, down when positive.</summary>
    /// <param name="rows">The rows.</param>
    public void ScrollBy(long rows) => ScrollTo(Top + rows);

    /// <summary>Puts a row at the top, as far as that leaves the last page whole.</summary>
    /// <param name="row">The row.</param>
    public void ScrollTo(long row) => Top = (int)Math.Clamp(row, 0, LastTop);

    /// <summary>Goes to the last page.</summary>
    public void GoToEnd() => ScrollTo(LastTop);

    /// <summary>Goes to a line, or to the end: as minus, to the end for line 0 or 1 too.</summary>
    /// <param name="line">The line's number, or <see langword="null"/> for the end.</param>
    public void GoToLine(int? line) => ScrollTo(line > 1 && document.FirstRowOf(line.Value - 1) is int row ? row : LastTop);

    /// <summary>Scrolls sideways when long lines do not wrap, no further right than the widest line.</summary>
    /// <param name="columns">The columns, right when positive.</param>
    public void ScrollSideways(long columns)
    {
        long left = Math.Clamp(Left + columns, 0, int.MaxValue);
        if (!document.Wraps && !(left > Left && left + Columns > document.WidestLine + document.NumberColumns))
        {
            Left = (int)left;
        }
    }

    /// <summary>Turns line numbers on or off.</summary>
    public void ToggleLineNumbers() => Layout(!document.HasLineNumbers, document.Wraps);

    /// <summary>Turns line wrapping on or off.</summary>
    public void ToggleWrapping() => Layout(document.HasLineNumbers, !document.Wraps);

    /// <summary>Turns follow mode on or off; as minus, either goes to the end.</summary>
    public void ToggleFollow()
    {
        Follows = !Follows;
        GoToEnd();
    }

    /// <summary>Puts the prompt back where a message is, else moves down.</summary>
    /// <param name="rows">The rows to move down.</param>
    public void DismissMessageOrScrollBy(int rows)
    {
        if (Message is null)
        {
            ScrollBy(rows);
        }

        Message = null;
    }

    /// <summary>Opens the search prompt.</summary>
    /// <param name="backwards">Whether <c>?</c> opened it.</param>
    public void OpenSearchPrompt(bool backwards)
    {
        search.IsBackwards = backwards;
        typing = new PagerSearchPrompt();
    }

    /// <summary>Goes to another match of the search, in its direction or against it.</summary>
    /// <param name="against">Whether against it.</param>
    /// <param name="count">How many matches.</param>
    public void GoToMatch(bool against, int count)
    {
        int? row = against == search.IsBackwards ? search.Down(Top, count) : search.Up(Top, count);
        if (row is int found)
        {
            ScrollTo(found);
        }
    }

    /// <summary>Draws the whole screen.</summary>
    /// <returns>The text and escape sequences.</returns>
    public string Draw()
    {
        (int top, Regex? term) = Preview();
        StringBuilder screen = new("\x1b[?2026h\x1b[?25l\x1b[H\x1b[2J");
        foreach (PagerRow row in document.Rows.Skip(top).Take(Height - 1))
        {
            string text = term is null ? row.Text : PagerText.Highlight(row.Text, term);
            text = document.Wraps ? text : PagerText.Crop(text, Left, Math.Max(Columns - document.NumberColumns, 0));
            screen.Append(document.Prefix(row)).Append(text).Append("\r\n");
        }

        screen.Append(CultureInfo.InvariantCulture, $"\x1b[0m\x1b[{Height};1H").Append(BottomRow());
        return screen.Append("\x1b[?2026l").ToString();
    }

    private string BottomRow()
    {
        if (typing is null)
        {
            string matches = search.Count == 0 ? string.Empty : $"{search.Mark + 1}/{search.Count}";
            return PagerPromptLine.Format(Columns, Message ?? prompt, Message is not null, number.ToString(), matches, Follows);
        }

        char opened = search.IsBackwards ? '?' : '/';
        return $"{opened}{typing.Term}\x1b[{Height};{typing.CursorColumns + 2}H\x1b[?25h";
    }

    // While a search is typed, its first match at or below the top row is shown at the top.
    private (int Top, Regex? Term) Preview()
    {
        Regex? term = typing is not null && typing.Term.Length > 1 && document.LineCount <= PreviewLineLimit
            ? PagerSearch.Compile(typing.Term)
            : null;
        return term is null ? (Top, search.Term) : new PagerSearch().Start(term, document.Rows, Top) is int row ? (Math.Min(row, LastTop), term) : (Top, search.Term);
    }

    private void PressAtSearchPrompt(PagerSearchPrompt open, PagerKey key)
    {
        PagerSearchStatus status = open.Press(key);
        if (status == PagerSearchStatus.Typing)
        {
            return;
        }

        typing = null;
        if (status == PagerSearchStatus.Confirmed && open.Term.Length > 0)
        {
            Search(open.Term);
        }
    }

    private void Search(string text)
    {
        Regex? term = PagerSearch.Compile(text);
        if (term is null)
        {
            Message = "Invalid regular expression. Press Enter";
        }
        else if (search.Start(term, document.Rows, Top) is int row)
        {
            ScrollTo(row);
        }
    }

    private void Layout(bool lineNumbers, bool wraps)
    {
        document.Layout(Columns, lineNumbers, wraps);
        search.Update(document.Rows, 0);
        Left = wraps ? 0 : Left;
        ScrollTo(Top);
    }
}
