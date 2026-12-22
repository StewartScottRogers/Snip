using System.Globalization;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

/// <summary>
/// A line of text being typed, as tview's <c>InputField</c>: the arrows, Home, End, Backspace, Delete, and Ctrl+A, E, D,
/// H, K, U and W edit it. Enter, Escape and Tab are left to the page it is on. Selecting and undoing are not supported.
/// </summary>
/// <param name="text">The text at the start, with the cursor after it.</param>
internal sealed class TextField(string text)
{
    // The marks that do not end a word between two letters, and between two digits (UAX #29); an underscore never does.
    private const string JoinsLetters = ".'’‘:·";
    private const string JoinsDigits = ".'’‘,;";

    private int cursor = text.Length;

    /// <summary>Gets the text.</summary>
    public string Text { get; private set; } = text;

    /// <summary>Acts on a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether it is one of the field's keys.</returns>
    public bool Press(KeyPress key)
    {
        switch (key.Kind)
        {
            case KeyKind.Character:
                Replace(cursor, cursor, key.Character.ToString());
                return true;
            case KeyKind.Backspace:
                Replace(Before(cursor), cursor, string.Empty);
                return true;
            case KeyKind.Delete:
                Replace(cursor, After(cursor), string.Empty);
                return true;
            case KeyKind.DeleteToLineEnd:
                Replace(cursor, Text.Length, string.Empty);
                return true;
            case KeyKind.DeleteWordBefore:
                Replace(WordStartBefore(cursor), cursor, string.Empty);
                return true;
            case KeyKind.DeleteLine:
                Replace(0, Text.Length, string.Empty);
                return true;
            default:
                return MoveCursor(key.Kind);
        }
    }

    /// <summary>Draws the field: as much of the text as fits, with the cursor in it.</summary>
    /// <param name="screen">The frame.</param>
    /// <param name="row">Its row.</param>
    /// <param name="column">Its first column.</param>
    /// <param name="width">Its width in columns; nothing is drawn in none.</param>
    /// <param name="style">How it is drawn.</param>
    /// <param name="hasFocus">Whether keys go to it, which shows the cursor.</param>
    public void Draw(ScreenBuffer screen, int row, int column, int width, CellStyle style, bool hasFocus)
    {
        if (width <= 0)
        {
            return;
        }

        int cursorColumn = new StyledText().Append(Text[..cursor], style).Width;
        int firstColumn = Math.Max(0, cursorColumn - width + 1);
        screen.Fill(new ScreenArea(row, column, 1, width), ScreenCell.Space(style));
        screen.Put(row, column, From(new StyledText().Append(Text, style), firstColumn), width);
        if (hasFocus)
        {
            screen.Cursor = (row, column + cursorColumn - firstColumn);
        }
    }

    // The cells from a column on; a wide character cut in half leaves a space.
    private static StyledText From(StyledText whole, int column)
    {
        StyledText rest = new();
        int next = 0;
        foreach (ScreenCell cell in whole.Cells)
        {
            if (next >= column)
            {
                rest.Append(cell);
            }
            else if (next + cell.Width > column)
            {
                rest.Append(ScreenCell.Space(cell.Style));
            }

            next += cell.Width;
        }

        return rest;
    }

    private static bool IsInWord(char first) => !char.IsWhiteSpace(first) && !char.IsPunctuation(first);

    private bool MoveCursor(KeyKind kind)
    {
        int? moved = Target(kind);
        cursor = moved ?? cursor;
        return moved is not null;
    }

    private int? Target(KeyKind kind) => kind switch
    {
        KeyKind.Left => Before(cursor),
        KeyKind.Right => After(cursor),
        KeyKind.Home or KeyKind.LineStart => 0,
        KeyKind.End or KeyKind.LineEnd => Text.Length,
        _ => null,
    };

    private void Replace(int start, int end, string inserted)
    {
        Text = string.Concat(Text.AsSpan(0, start), inserted, Text.AsSpan(end));
        cursor = start + inserted.Length;
    }

    private int Before(int index) => StringInfo.ParseCombiningCharacters(Text).LastOrDefault(start => start < index);

    private int After(int index) => index + StringInfo.GetNextTextElementLength(Text, index);

    // tview's moveWordLeft: the last start of a word that has more than one character before the cursor, else the text's start.
    private int WordStartBefore(int index) =>
        StringInfo.ParseCombiningCharacters(Text).LastOrDefault(start => start > 0 && After(start) < index && StartsWord(start));

    private bool StartsWord(int start) => IsInWord(Text[start]) && !IsInWord(Text[start - 1]) && !IsJoined(start);

    // Whether the mark before a character is inside a word, as the dot of export.json.
    private bool IsJoined(int start) =>
        Text[start - 1] == '_' || IsJoined(start, JoinsLetters, char.IsLetter) || IsJoined(start, JoinsDigits, char.IsDigit);

    private bool IsJoined(int start, string marks, Func<char, bool> isJoinable) =>
        start > 1 && marks.Contains(Text[start - 1]) && isJoinable(Text[start - 2]) && isJoinable(Text[start]);
}
