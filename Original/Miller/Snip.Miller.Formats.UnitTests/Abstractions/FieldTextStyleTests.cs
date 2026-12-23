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
    [DataRow("\u009b2J\u0085\uFFFD\u00e9\U0001F600", "\u009b2J\u0085\uFFFD\u00e9\U0001F600", DisplayName = "C1 and beyond stay")]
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
}
