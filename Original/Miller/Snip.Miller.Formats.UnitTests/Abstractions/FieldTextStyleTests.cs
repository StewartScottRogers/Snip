using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Each expected text was measured with mlr 6.24.0 at a pseudo-terminal: <c>mlr -M cat</c>.</summary>
[TestClass]
public sealed class FieldTextStyleTests
{
    private static readonly FieldTextStyle Terminal = new() { ControlCharactersAsText = true };

    [TestMethod]
    [DataRow("x\u001b]0;owned\u0007y", "x^[]0;owned^Gy", DisplayName = "escape and bell")]
    [DataRow("\0\u0001\b\v\f\u000e\u001f", "^@^A^H^K^L^N^_", DisplayName = "other C0 controls")]
    [DataRow("\u007f3", "^?3", DisplayName = "delete")]
    [DataRow("a\tb\r\nc", "a\tb\r\nc", DisplayName = "tab and line ends stay")]
    [DataRow("\u0080\u0085\u009b2J\u009d\u009f", "\\u0080\\u0085\\u009b2J\\u009d\\u009f", DisplayName = "C1 controls")]
    [DataRow("\u00a0\uFFFD\u00e9\U0001F600", "\u00a0\uFFFD\u00e9\U0001F600", DisplayName = "everything from U+00A0 stays")]
    [DataRow("^[ plain", "^[ plain", DisplayName = "plain text")]
    [DataRow("", "", DisplayName = "empty")]
    public void NameValueAndWithoutControls_ControlCharactersAsText_WriteThemAsMillerDoes(string text, string expected)
    {
        Assert.AreEqual(expected, Terminal.Name(text));
        Assert.AreEqual(expected, Terminal.Value(text));
        Assert.AreEqual(expected, Terminal.WithoutControls(text));
    }

    [TestMethod]
    public void WithoutControls_EveryC0ControlAndDelete_LeavesNoneButTabAndLineEnds()
    {
        string controls = string.Concat(Enumerable.Range(0, 0x20).Append(0x7F).Select(code => (char)code));

        string shown = Terminal.WithoutControls(controls);

        Assert.AreEqual("\t\n\r", string.Concat(shown.Where(character => character < ' ' || character == '\u007f')));
        Assert.AreEqual(shown, Terminal.WithoutControls(shown));
    }

    [TestMethod]
    public void NameValueAndWithoutControls_Unchanged_GiveTheTextItself()
    {
        const string text = "x\u001b]0;owned\u0007y\u007f";

        Assert.AreSame(text, FieldTextStyle.Unchanged.Name(text));
        Assert.AreSame(text, FieldTextStyle.Unchanged.Value(text));
        Assert.AreSame(text, FieldTextStyle.Unchanged.WithoutControls(text));
    }

    [TestMethod]
    [DataRow("a\u001b[31mb", "a^[[31mb", DisplayName = "the data's own colour")]
    [DataRow("\u001b[0m", "^[[0m", DisplayName = "the data's own reset")]
    [DataRow("", "", DisplayName = "empty")]
    public void NameAndValue_ColoursAtATerminal_GoAroundTheTextWithoutItsControls(string text, string shown)
    {
        FieldTextStyle style = Terminal with { Colours = new("\u001b[1m", "\u001b[4m") };

        Assert.AreEqual($"\u001b[1m{shown}\u001b[0m", style.Name(text));
        Assert.AreEqual($"\u001b[4m{shown}\u001b[0m", style.Value(text));
        Assert.AreEqual(shown, style.WithoutControls(text));
    }

    [TestMethod]
    public void AwayFromTheTerminal_HasTheRunsColoursAndKeepsControls()
    {
        using MillerRunColours run = MillerRunColours.StartRun();
        Assert.AreSame(FieldTextStyle.Unchanged, FieldTextStyle.AwayFromTheTerminal);

        run.Colours = new("<n>", "<v>");

        Assert.AreEqual("<n>\u0001\u001b[0m", FieldTextStyle.AwayFromTheTerminal.Name("\u0001"));
        Assert.AreEqual("<v>\u0001\u001b[0m", FieldTextStyle.AwayFromTheTerminal.Value("\u0001"));
    }

    /// <summary>A terminal that is not in UTF-8 obeys the bytes 80 to 9F (ADR-0415). The second half of a surrogate pair can look like one.</summary>
    [TestMethod]
    public void WithoutControls_ByteThatIsNotUtf8_IsTextWhenATerminalMayObeyIt()
    {
        FieldTextStyle style = new() { ControlCharactersAsText = true };

        Assert.AreEqual("\\x9b2J\\x80\\x9f\udca0\udcff\U0001F480^[", style.WithoutControls("\udc9b2J\udc80\udc9f\udca0\udcff\U0001F480\u001b"));
        Assert.AreEqual("\\x9b", style.Name("\udc9b"));
        Assert.AreEqual("\udc9b", FieldTextStyle.Unchanged.Value("\udc9b"));
    }
}
