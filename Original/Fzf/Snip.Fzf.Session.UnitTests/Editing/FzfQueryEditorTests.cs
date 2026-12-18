using System.Text;

namespace Snip.Fzf.Session.Editing;

// Measured with the pinned fzf 0.76.0 under a pseudo-terminal (script in WSL, 40 by 10, LANG=C.UTF-8) on 2026-12-18:
// fzf --query Q, the keys after fixed waits, then "|" and Enter bound to print-query, so the printed query shows the
// cursor. Each edit is pinned on ASCII, wide characters (日本語), a combining mark (e + U+0301, one rune each) and an
// empty query; rows marked "measured" were read from fzf, the rest follow from the same rules in src/terminal.go.
[TestClass]
public sealed partial class FzfQueryEditorTests
{
    private const string Combining = "e\u0301";

    [TestMethod]
    [DataRow("a|c", 'b', "ab|c")]
    [DataRow("日|語", '本', "日本|語")]
    [DataRow("e|", '\u0301', "e\u0301|")]
    [DataRow("|", 'x', "x|")]
    public void Insert_Character_GoesInAtTheCursorAndMovesPastIt(string before, char typed, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.Insert(new Rune(typed));

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(1, editor.ChangeCount);
    }

    [TestMethod]
    public void Insert_CharacterOutsideTheBasicPlane_IsOneCursorPosition()
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("a|b");

        editor.Insert(new Rune(0x1F600));

        Assert.AreEqual("a\U0001F600|b", QueryAtCursor.Show(editor));
        Assert.AreEqual(2, editor.Cursor);
        Assert.AreEqual(3, editor.Length);
    }

    [TestMethod]
    [DataRow("a|d", "bc", "abc|d")] // measured with put(XY): ab, Left, put gives aXY|b
    [DataRow("日|", "本語", "日本語|")]
    [DataRow("|x", Combining, "e\u0301|x")]
    [DataRow("|", "", "|")]
    public void Put_Text_GoesInAtTheCursorAndMovesPastIt(string before, string pasted, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.Put(pasted);

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("ab|c", "a|bc")] // measured
    [DataRow("日本|語", "日|本語")] // measured from the end
    [DataRow("e\u0301|", "e|\u0301")] // measured: the mark is its own rune
    [DataRow("|", "|")] // measured
    public void BackwardChar_Query_MovesOneRuneLeft(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.BackwardChar();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("a|bc", "ab|c")] // measured
    [DataRow("日|本語", "日本|語")]
    [DataRow("e|\u0301", "e\u0301|")]
    [DataRow("|", "|")]
    [DataRow("abc|", "abc|")] // measured
    public void ForwardChar_Query_MovesOneRuneRight(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.ForwardChar();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("ab|c", "|abc")] // measured
    [DataRow("日本|語", "|日本語")]
    [DataRow("e\u0301|", "|e\u0301")]
    [DataRow("|", "|")]
    public void BeginningOfLine_Query_MovesToTheStart(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.BeginningOfLine();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|abc", "abc|")] // measured
    [DataRow("日|本語", "日本語|")]
    [DataRow("e|\u0301", "e\u0301|")]
    [DataRow("|", "|")]
    public void EndOfLine_Query_MovesToTheEnd(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.EndOfLine();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("abc|", "ab|", false)] // measured
    [DataRow("日本語|", "日本|", false)]
    [DataRow("e\u0301|", "e|", false)] // measured: only the mark goes
    [DataRow("|", "|", true)] // measured
    [DataRow("|abc", "|abc", false)]
    public void BackwardDeleteChar_Query_DeletesTheRuneBeforeTheCursor(string before, string after, bool reportsEmpty)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool wasEmpty = editor.BackwardDeleteChar();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(reportsEmpty, wasEmpty);
    }

    [TestMethod]
    [DataRow("ab|", "a|", false)] // measured: ab gives a|
    [DataRow("日本|", "日|", false)]
    [DataRow("e\u0301|", "e|", false)]
    [DataRow("|", "|", true)] // measured: fzf quits, exit 130
    public void BackwardDeleteCharEof_Query_DeletesOrReportsTheEmptyQuery(string before, string after, bool quits)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool reported = editor.BackwardDeleteCharEof();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(quits, reported);
    }

    [TestMethod]
    [DataRow("|abc", "|bc", true)] // measured
    [DataRow("|日本語", "|本語", true)] // measured
    [DataRow("e|\u0301", "e|", true)]
    [DataRow("|", "|", false)]
    [DataRow("abc|", "abc|", false)] // measured
    public void DeleteChar_Query_DeletesTheRuneAtTheCursor(string before, string after, bool deletes)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool deleted = editor.DeleteChar();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(deletes, deleted);
    }

    [TestMethod]
    [DataRow("|abc", "|bc", false)] // measured
    [DataRow("|日本語", "|本語", false)]
    [DataRow("|e\u0301", "|\u0301", false)]
    [DataRow("|", "|", true)] // measured: fzf quits, exit 130
    [DataRow("abc|", "abc|", false)] // measured: nothing happens
    public void DeleteCharEof_Query_DeletesOrReportsTheEmptyQuery(string before, string after, bool quits)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool reported = editor.DeleteCharEof();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(quits, reported);
    }

    [TestMethod]
    [DataRow("foo|bar", "foo|", "bar")] // measured: foo bar, Home, Alt-F, kill-line gives foo|
    [DataRow("日本|語", "日本|", "語")]
    [DataRow("e|\u0301", "e|", "\u0301")]
    [DataRow("|", "|", "")]
    public void KillLine_Query_KillsFromTheCursorToTheEnd(string before, string after, string killed)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.KillLine();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(killed, editor.KillBuffer);
    }

    [TestMethod]
    [DataRow("foo b|ar", "|ar", "foo b", false)] // measured
    [DataRow("日本|語", "|語", "日本", false)] // measured
    [DataRow("e\u0301|x", "|x", Combining, false)]
    [DataRow("|", "|", "", true)]
    public void UnixLineDiscard_Query_KillsFromTheStartToTheCursor(string before, string after, string killed, bool reportsEmpty)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool wasEmpty = editor.UnixLineDiscard();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(killed, editor.KillBuffer);
        Assert.AreEqual(reportsEmpty, wasEmpty);
    }

    [TestMethod]
    [DataRow("ab|c", "c|ab")] // kill-line, Home, yank
    [DataRow("日|本語", "本語|日")] // measured
    [DataRow("e|\u0301", "\u0301|e")] // measured
    public void Yank_AfterAKill_PutsTheKilledTextBackAtTheCursor(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);
        editor.KillLine();
        editor.BeginningOfLine();

        editor.Yank();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|ab")] // measured: nothing killed, nothing yanked
    [DataRow("|")]
    public void Yank_NothingKilled_LeavesTheQueryUnchanged(string query)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(query);

        editor.Yank();

        Assert.AreEqual(query, QueryAtCursor.Show(editor));
        Assert.AreEqual(0, editor.ChangeCount);
    }

    [TestMethod]
    public void Yank_AfterTwoKills_PutsBackOnlyTheSecond()
    {
        // measured: abc def, Ctrl-W, Ctrl-W, Ctrl-Y gives "abc |"; fzf keeps one kill, not a ring.
        FzfQueryEditor editor = QueryAtCursor.Parse("abc def|");
        editor.UnixWordRubout();
        editor.UnixWordRubout();

        editor.Yank();

        Assert.AreEqual("abc |", QueryAtCursor.Show(editor));
        Assert.AreEqual("abc ", editor.KillBuffer);
    }

    [TestMethod]
    public void Yank_AtTheStart_InsertsBeforeTheRest()
    {
        // measured: abc def, Ctrl-W, Ctrl-A, Ctrl-Y gives "def|abc ".
        FzfQueryEditor editor = QueryAtCursor.Parse("abc def|");
        editor.UnixWordRubout();
        editor.BeginningOfLine();

        editor.Yank();

        Assert.AreEqual("def|abc ", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("ab|c")] // measured
    [DataRow("日本|語")]
    [DataRow("e\u0301|")]
    [DataRow("|")]
    public void ClearQuery_Query_EmptiesItAndKeepsTheKillBuffer(string before)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("x|");
        editor.BackwardKillWord();
        editor.Put(before.Replace("|", string.Empty, StringComparison.Ordinal));

        editor.ClearQuery();

        Assert.AreEqual("|", QueryAtCursor.Show(editor));
        Assert.AreEqual("x", editor.KillBuffer);
    }

    [TestMethod]
    public void Cancel_Query_KillsTheWholeQuery()
    {
        // measured: abc, cancel, Ctrl-Y gives "abc|".
        FzfQueryEditor editor = QueryAtCursor.Parse("a|bc");

        bool quits = editor.Cancel();

        Assert.IsFalse(quits);
        Assert.AreEqual("|", QueryAtCursor.Show(editor));
        Assert.AreEqual("abc", editor.KillBuffer);
    }

    [TestMethod]
    public void Cancel_EmptyQuery_ReportsThatFzfQuits()
    {
        // measured: cancel on an empty query exits 130.
        FzfQueryEditor editor = new();

        bool quits = editor.Cancel();

        Assert.IsTrue(quits);
        Assert.AreEqual(0, editor.ChangeCount);
    }

    [TestMethod]
    public void ChangeQuery_NewText_ReplacesItWithTheCursorAtTheEnd()
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("a|b");

        editor.ChangeQuery("日本");

        Assert.AreEqual("日本|", QueryAtCursor.Show(editor));
        Assert.AreEqual(1, editor.ChangeCount);
    }

    [TestMethod]
    public void ChangeQuery_SameText_DoesNotCountAChange()
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("a|b");

        editor.ChangeQuery("ab");

        Assert.AreEqual("ab|", QueryAtCursor.Show(editor));
        Assert.AreEqual(0, editor.ChangeCount);
    }

    [TestMethod]
    public void ChangeCount_MotionsAndEdits_CountsOnlyEditsThatChangeTheText()
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("abc|");

        editor.BackwardChar();
        editor.BackwardWord();
        editor.DeleteChar();
        editor.KillWord();
        editor.KillWord();

        Assert.AreEqual(2, editor.ChangeCount);
        Assert.AreEqual(string.Empty, editor.Text);
    }

    [TestMethod]
    [DataRow(-3, 0)]
    [DataRow(2, 2)]
    [DataRow(9, 3)]
    public void MoveCursorTo_Position_KeepsTheCursorWithinTheQuery(int position, int cursor)
    {
        FzfQueryEditor editor = new("日本語", filepathWord: false);

        editor.MoveCursorTo(position);

        Assert.AreEqual(cursor, editor.Cursor);
    }

    [TestMethod]
    public void Constructor_Query_PutsTheCursorAtTheEnd()
    {
        FzfQueryEditor editor = new("foo", filepathWord: false);

        Assert.AreEqual(3, editor.Cursor);
        Assert.IsFalse(editor.IsEmpty);
        Assert.AreEqual("foo", editor.Text);
    }

    [TestMethod]
    public void Constructor_Default_IsAnEmptyQuery()
    {
        FzfQueryEditor editor = new();

        Assert.IsTrue(editor.IsEmpty);
        Assert.AreEqual(0, editor.Cursor);
        Assert.AreEqual(string.Empty, editor.KillBuffer);
    }

    [TestMethod]
    public void CursorColumn_WideCharacters_IsTheWidthOfTheTextBeforeTheCursor()
    {
        // measured: 日本語 then Left puts the cursor at column 7 (1-based) after the two-cell prompt "> ".
        FzfQueryEditor editor = QueryAtCursor.Parse("日本|語");

        int column = editor.CursorColumn(text => text.EnumerateRunes().Count() * 2);

        Assert.AreEqual(4, column);
    }

    [TestMethod]
    public void CursorColumn_BetweenALetterAndItsMark_MeasuresTheLetterOnly()
    {
        // measured: e + U+0301 then Left leaves the cursor at column 4, as at the end.
        FzfQueryEditor editor = QueryAtCursor.Parse("e|\u0301");
        string measured = string.Empty;

        editor.CursorColumn(text => (measured = text).Length);

        Assert.AreEqual("e", measured);
    }

    [TestMethod]
    public void TransposeChars_NotAnFzfAction_IsNotOffered()
    {
        // measured: fzf 0.76.0 --bind ctrl-q:transpose-chars prints "unknown action: transpose-chars" and exits 2, so the
        // keymap rejects the name and the editor has no such edit.
        System.Reflection.MethodInfo? transpose = typeof(FzfQueryEditor).GetMethod("TransposeChars");

        Assert.IsNull(transpose);
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        FzfQueryEditor editor = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfQueryEditor(null!, filepathWord: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => editor.Put(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => editor.ChangeQuery(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => editor.CursorColumn(null!));
    }
}
