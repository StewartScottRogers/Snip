using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Widgets;

[TestClass]
public sealed class TextFieldTests
{
    [TestMethod]
    [DataRow("ab", "Backspace", "a|")]
    [DataRow("ab", "Home Backspace", "|ab")]
    [DataRow("ab", "Home Delete", "|b")]
    [DataRow("ab", "Delete", "ab|")]
    [DataRow("abc", "Left Left DeleteToLineEnd", "a|")]
    [DataRow("abc", "Left DeleteLine", "|")]
    [DataRow("abc", "LineStart Right", "a|bc")]
    [DataRow("abc", "LineStart LineEnd", "abc|")]
    [DataRow("abc", "Home End Right", "abc|")]
    [DataRow("abc", "Up", "|abc")]
    [DataRow("abc", "Home PageDown PageUp", "|abc")]
    [DataRow("abc", "Home PageDown", "abc|")]
    [DataRow("e\u0301x", "Left Backspace", "|x")]
    public void Press_EditingKeys_EditAtTheCursor(string text, string keys, string expected) =>
        Assert.AreEqual(expected, After(text, keys));

    [TestMethod]
    [DataRow("one two", "", "one |")]
    [DataRow("one two", "Left Left", "|wo")]
    [DataRow("one", "", "|")]
    [DataRow("a export.json", "", "a |")]
    [DataRow("a export_json", "", "a |")]
    [DataRow("a 10.25", "", "a |")]
    [DataRow("a.25", "", "a.|")]
    [DataRow("10.ab", "", "10.|")]
    [DataRow("a b.25", "", "a b.|")]
    [DataRow("a-bcd", "", "a-|")]
    [DataRow(".abc", "", ".|")]
    public void Press_DeleteWordBefore_DeletesBackToAWordsStart(string text, string moves, string expected) =>
        Assert.AreEqual(expected, After(text, moves + " DeleteWordBefore"));

    [TestMethod]
    public void Press_Characters_AreInsertedAtTheCursor()
    {
        TextField field = new("ac");
        field.Press(new KeyPress(KeyKind.Left));

        bool isTaken = field.Press(KeyPress.Typed('b'));

        Assert.IsTrue(isTaken);
        Assert.AreEqual("abc", field.Text);
    }

    [TestMethod]
    [DataRow(nameof(KeyKind.Enter))]
    [DataRow(nameof(KeyKind.Escape))]
    [DataRow(nameof(KeyKind.Tab))]
    [DataRow(nameof(KeyKind.Down))]
    public void Press_KeysOfThePage_AreNotTaken(string key)
    {
        TextField field = new("a");

        Assert.IsFalse(field.Press(new KeyPress(Enum.Parse<KeyKind>(key))));
        Assert.AreEqual("a", field.Text);
    }

    [TestMethod]
    [DataRow("one two", 7, "ne two", 6)]
    [DataRow("one", 7, "one", 3)]
    [DataRow("a界b", 4, "界b", 3)]
    [DataRow("界b", 3, " b", 2)]
    public void Draw_KeepsTheCursorInTheField(string text, int width, string expected, int cursor)
    {
        ScreenBuffer screen = new(10, 1);

        new TextField(text).Draw(screen, 0, 0, width, default, hasFocus: true);

        Assert.AreEqual(expected, SessionDriver.Rows(screen)[0]);
        Assert.AreEqual((0, cursor), screen.Cursor);
    }

    [TestMethod]
    [DataRow(0, true, "")]
    [DataRow(5, false, "one")]
    public void Draw_NoWidthOrNoFocus_ShowsNoCursor(int width, bool hasFocus, string expected)
    {
        ScreenBuffer screen = new(10, 1);

        new TextField("one").Draw(screen, 0, 0, width, default, hasFocus);

        Assert.AreEqual(expected, SessionDriver.Rows(screen)[0]);
        Assert.IsNull(screen.Cursor);
    }

    // As the pinned gdu 6.0.0 drew it in a pseudo-terminal when the second filter's line opened and closed beside the first.
    [TestMethod]
    [DataRow(4, 2, "", "al", -1)]
    [DataRow(4, 2, "Left Left", "al", 1)]
    [DataRow(2, 4, "", "m", 1)]
    [DataRow(2, 4, "Right", "alm", 3)]
    [DataRow(1, 1, "", "m", -1)]
    public void Draw_AnotherWidth_ScrollsOnlyWithAKey(int first, int second, string keys, string expected, int cursor)
    {
        TextField field = new("alm");
        field.Draw(new ScreenBuffer(10, 1), 0, 0, first, default, hasFocus: false);
        ScreenBuffer screen = new(10, 1);
        field.Draw(new ScreenBuffer(10, 1), 0, 0, second, default, hasFocus: false);
        foreach (string key in keys.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            field.Press(new KeyPress(Enum.Parse<KeyKind>(key)));
        }

        field.Draw(screen, 0, 0, second, default, hasFocus: true);

        Assert.AreEqual(expected, SessionDriver.Rows(screen)[0]);
        Assert.AreEqual(cursor < 0 ? null : (0, cursor), screen.Cursor);
    }

    // The text with a bar where the cursor is, found by typing one.
    private static string After(string text, string keys)
    {
        TextField field = new(text);
        foreach (string key in keys.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            field.Press(new KeyPress(Enum.Parse<KeyKind>(key)));
        }

        field.Press(KeyPress.Typed('|'));
        return field.Text;
    }
}
