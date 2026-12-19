namespace Snip.Fzf.Session.Editing;

// Word motions and kills, measured as the other half of this class says. A word is a run of letters and numbers
// (\pL\pN), so a combining mark, which is neither, ends one.
public sealed partial class FzfQueryEditorTests
{
    [TestMethod]
    [DataRow("foo bar-baz|", "foo bar-|baz")] // measured
    [DataRow("日本 語|", "日本 |語")] // measured
    [DataRow("e\u0301x|", "e\u0301|x")] // measured
    [DataRow("|", "|")]
    [DataRow("café-naïve|", "café-|naïve")] // measured: precomposed letters are letters
    [DataRow("a 😀b|", "a 😀|b")] // measured: an emoji is no letter
    public void BackwardWord_Query_MovesToTheStartOfTheWordBefore(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.BackwardWord();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    public void BackwardWord_Twice_MovesTwoWords()
    {
        // measured: foo bar-baz, Alt-B Alt-B gives "foo |bar-baz".
        FzfQueryEditor editor = QueryAtCursor.Parse("foo bar-baz|");

        editor.BackwardWord();
        editor.BackwardWord();

        Assert.AreEqual("foo |bar-baz", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|foo bar-baz", "foo| bar-baz")] // measured
    [DataRow("|日本 語", "日本| 語")] // measured
    [DataRow("|e\u0301x", "e|\u0301x")] // measured
    [DataRow("|", "|")] // measured
    [DataRow("|foo", "foo|")] // measured: the last rune ends a word
    [DataRow("|ab12 cd", "ab12| cd")] // measured: numbers are word runes
    [DataRow("|  \n", "|  \n")] // fzf's (.$): a final line feed is no word end
    public void ForwardWord_Query_MovesPastTheEndOfTheWordAfter(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.ForwardWord();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    public void ForwardWord_Twice_MovesTwoWords()
    {
        // measured: foo bar-baz, Home, Alt-F Alt-F gives "foo bar|-baz".
        FzfQueryEditor editor = QueryAtCursor.Parse("|foo bar-baz");

        editor.ForwardWord();
        editor.ForwardWord();

        Assert.AreEqual("foo bar|-baz", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("foo bar-baz|", "foo bar-|", "baz", false)] // measured
    [DataRow("日本 語|", "日本 |", "語", false)] // measured
    [DataRow("e\u0301x|", "e\u0301|", "x", false)] // measured
    [DataRow("|", "|", "", true)]
    [DataRow("|abc", "|abc", "", false)]
    public void BackwardKillWord_Query_KillsBackToTheStartOfTheWord(string before, string after, string killed, bool reportsEmpty)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool wasEmpty = editor.BackwardKillWord();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(killed, editor.KillBuffer);
        Assert.AreEqual(reportsEmpty, wasEmpty);
    }

    [TestMethod]
    [DataRow('/', "a/b/|")] // measured: fzf --filepath-word on Linux and macOS
    [DataRow('\\', "|")] // fzf on Windows separates with \, which a/b/c d lacks, so the whole query goes
    public void BackwardKillWord_FilepathWord_KillsBackToTheLastSeparator(char separator, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse("a/b/c d|", separator);

        editor.BackwardKillWord();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    public void BackwardKillWord_FilepathWordOff_KillsBackToTheLastWord()
    {
        // measured: fzf without --filepath-word on a/b/c d gives "a/b/c |".
        FzfQueryEditor editor = QueryAtCursor.Parse("a/b/c d|");

        editor.BackwardKillWord();

        Assert.AreEqual("a/b/c |", QueryAtCursor.Show(editor));
        Assert.AreEqual("d", editor.KillBuffer);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void BackwardKillWord_FilepathWordOnUnix_UsesTheSlash()
    {
        FzfQueryEditor editor = new("a/b/c d", filepathWord: true);

        editor.BackwardKillWord();

        Assert.AreEqual("a/b/|", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void BackwardKillWord_FilepathWordOnWindows_UsesTheBackslash()
    {
        FzfQueryEditor editor = new("a\\b\\c d", filepathWord: true);

        editor.BackwardKillWord();

        Assert.AreEqual("a\\b\\|", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    public void ForwardWord_FilepathWord_StopsBeforeEachSeparator()
    {
        // measured: fzf --filepath-word on a/b/c d, Home, Alt-F Alt-F gives "a/b|/c d".
        FzfQueryEditor editor = QueryAtCursor.Parse("|a/b/c d", '/');

        editor.ForwardWord();
        editor.ForwardWord();

        Assert.AreEqual("a/b|/c d", QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|foo bar", "| bar", "foo")] // measured
    [DataRow("|日本 語", "| 語", "日本")] // measured
    [DataRow("|e\u0301x", "|\u0301x", "e")] // measured
    [DataRow("|", "|", "")]
    [DataRow("f|oo bar", "f| bar", "oo")] // measured
    public void KillWord_Query_KillsForwardPastTheEndOfTheWord(string before, string after, string killed)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.KillWord();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(killed, editor.KillBuffer);
    }

    [TestMethod]
    [DataRow("foo/bar baz-qux |", "foo/bar |", "baz-qux ", false)] // measured
    [DataRow("日本 語|", "日本 |", "語", false)]
    [DataRow("a e\u0301|", "a |", Combining, false)] // measured
    [DataRow("|", "|", "", true)]
    [DataRow("a\u3000b|", "|", "a\u3000b", false)] // measured: only ASCII white space separates
    public void UnixWordRubout_Query_KillsBackToTheLastWhiteSpace(string before, string after, string killed, bool reportsEmpty)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        bool wasEmpty = editor.UnixWordRubout();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
        Assert.AreEqual(killed, editor.KillBuffer);
        Assert.AreEqual(reportsEmpty, wasEmpty);
    }

    [TestMethod]
    [DataRow("fooBar baz|", "fooBar |baz")] // measured
    [DataRow("fooBar |baz", "foo|Bar baz")] // measured: the second press
    [DataRow("|", "|")]
    public void BackwardSubword_Query_AlsoStopsAtACamelHump(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.BackwardSubword();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|fooBar baz", "foo|Bar baz")] // measured
    [DataRow("|", "|")]
    public void ForwardSubword_Query_AlsoStopsAtACamelHump(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.ForwardSubword();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("|fooBar baz", "|Bar baz")] // measured
    [DataRow("|", "|")]
    public void KillSubword_Query_KillsForwardToTheCamelHump(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.KillSubword();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }

    [TestMethod]
    [DataRow("fooBar|", "foo|")] // measured
    [DataRow(" aB|", " |")] // measured: matches never overlap, so " a" hides "aB"
    [DataRow("|", "|")]
    public void BackwardKillSubword_Query_KillsBackToTheCamelHump(string before, string after)
    {
        FzfQueryEditor editor = QueryAtCursor.Parse(before);

        editor.BackwardKillSubword();

        Assert.AreEqual(after, QueryAtCursor.Show(editor));
    }
}
