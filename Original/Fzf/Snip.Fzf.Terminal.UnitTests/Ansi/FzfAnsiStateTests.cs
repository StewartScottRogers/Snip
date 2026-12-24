using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Model;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Terminal.Ansi;

/// <summary>
/// <see cref="FzfAnsiState"/> and <see cref="FzfAnsiSgr"/> on the sequences measured on fzf 0.76.0: a preview of one letter
/// after each sequence, its cell's style read.
/// </summary>
[TestClass]
public sealed class FzfAnsiStateTests
{
    private const A All = A.Bold | A.Dim | A.Italic | A.Underline | A.Blink | A.Reverse | A.Strikethrough;

    [TestMethod]
    [DataRow("\u001b[1;2;3;4;5;7;9m", All)]
    [DataRow("\u001b[1;2;3;4;5;7;9m\u001b[22;23;24;25;27;29m", A.None)]
    [DataRow("\u001b[1m\u001b[m", A.None)]
    [DataRow("\u001b[1m\u001b[;m", A.None)]
    [DataRow("\u001b[1m\u001b[0m", A.None)]
    [DataRow("\u001b[1;?m", A.Bold)]
    [DataRow("\u001b[6m", A.None)]
    [DataRow("\u001b[21m", A.None)]
    [DataRow("\u001b[4:3m", A.Underline)]
    [DataRow("\u001b[4:m", A.Underline)]
    [DataRow("\u001b[4:3m\u001b[4:0m", A.None)]
    [DataRow("\u001b[58;5;3m", A.None)]
    [DataRow("\u001b[58;2;1;2;3;1m\u001b[59m", A.Bold)]
    [DataRow("\u001b[1A", A.None)]
    [DataRow("\u001b(m", A.None)]
    public void Over_AttributeSequences_GivesTheirAttributes(string sequences, A expected) =>
        Assert.AreEqual(Style(Default, expected), StyleAfter(sequences));

    [TestMethod]
    public void Over_ColourSequences_GivesTheirColours()
    {
        Assert.AreEqual(Style(Ansi(9), Ansi(10)), StyleAfter("\u001b[91;102m"));
        Assert.AreEqual(Style(Ansi(1), Ansi(2)), StyleAfter("\u001b[31;42m"));
        Assert.AreEqual(CellStyle.Default, StyleAfter("\u001b[91;102m\u001b[39;49m"));
        Assert.AreEqual(Style(Default, Ansi(9), A.Bold), StyleAfter("\u001b[48;5;9;1m"));
        Assert.AreEqual(Style(TerminalColour.FromRgb(1, 2, 3)), StyleAfter("\u001b[38;2;1;2;3m"));
        Assert.AreEqual(Style(TerminalColour.FromRgb(0x2c, 1, 2)), StyleAfter("\u001b[38;2;300;1;2m"));
        Assert.AreEqual(Style(TerminalColour.FromRgb(0, 0, 1)), StyleAfter("\u001b[38;5;16777217m"));
    }

    [TestMethod]
    public void Over_ColourCutShort_UnsetsIt()
    {
        Assert.AreEqual(CellStyle.Default, StyleAfter("\u001b[31m\u001b[38;5m"));
        Assert.AreEqual(Style(Ansi(1), A.Bold), StyleAfter("\u001b[31m\u001b[38;9;1m"));
    }

    [TestMethod]
    public void Over_PreviewColours_FillWhatIsUnsetAndIndexPastThePaletteIsTheTerminalsDefault()
    {
        CellStyle plain = Style(Ansi(3), Ansi(4));

        Assert.AreEqual(plain, FzfAnsiState.None.Over(plain, true));
        Assert.AreEqual(Style(Default, Ansi(4)), FzfAnsiState.None.After("\u001b[38;5;300m").Over(plain, true));
        Assert.AreEqual(Style(Ansi(3), Ansi(4), A.Bold), FzfAnsiState.None.After("\u001b[1;31m").Over(plain, false));
    }

    [TestMethod]
    [DataRow("\u001b[K", 4L)]
    [DataRow("\u001b[0K", 4L)]
    [DataRow("\u001b[1K", FzfAnsiState.Unset)]
    public void After_EraseToTheLinesEnd_FillsWithTheBackground(string sequence, long expected) =>
        Assert.AreEqual(expected, FzfAnsiState.None.After("\u001b[44m").After(sequence).LineBackground);

    [TestMethod]
    [DataRow("\u001b[1;2;3;4;5;7;9m", "\u001b[1;2;3;4;5;7;9m")]
    [DataRow("\u001b[31;102m", "\u001b[38;5;1;48;5;10m")]
    [DataRow("\u001b[1;38;2;300;1;2;48;5;200m", "\u001b[1;38;2;44;1;2;48;5;200m")]
    [DataRow("\u001b[38;5;300;4m", "\u001b[4m", DisplayName = "An index past the palette has no code")]
    [DataRow("\u001b[38;5;300m", "")]
    [DataRow("\u001b[31m\u001b[0m", "")]
    [DataRow("\u001b]0;title\u0007\u001b(Btext", "")]
    public void ToSequence_AState_IsOnlyTheCodesThatSetItAgain(string sequences, string expected)
    {
        FzfAnsiState state = FzfAnsiState.None.AfterLine(sequences);

        Assert.AreEqual(expected, state.ToSequence());
        Assert.AreEqual(state.Over(CellStyle.Default, true), FzfAnsiState.None.AfterLine(expected).Over(CellStyle.Default, true));
    }

    [TestMethod]
    public void AfterLine_LinesThatLeaveAColourOpen_KeepsItWithoutTheLineFill()
    {
        FzfAnsiState red = FzfAnsiState.None.AfterLine("a\u001b[41mb\u001b[K");

        Assert.AreEqual(FzfAnsiState.None with { Background = 1 }, red);
        Assert.AreEqual(red, red.AfterLine("no codes"));
        Assert.AreEqual(red with { Attributes = A.Bold }, red.AfterLine("a\u001b[1mb"));
        Assert.AreEqual(FzfAnsiState.None, red.AfterLine("a\u001b[mb"));
    }

    [TestMethod]
    [DataRow("a\u001b")]
    [DataRow("a\u001b[")]
    [DataRow("a\u001b[31;1")]
    [DataRow("a\u001b]0;title without an end")]
    [DataRow("a\u001b]8;;http://example.com")]
    public void AfterLine_ASequenceWithoutItsEnd_ChangesNothing(string line)
    {
        FzfAnsiState bold = FzfAnsiState.None with { Attributes = A.Bold };

        Assert.AreEqual(bold, bold.AfterLine(line));
        Assert.AreEqual(bold, bold.AfterLine(line).AfterLine("m next \u0007"));
    }

    [TestMethod]
    public void AfterLine_AVeryLongSequence_IsReadOrLeftWhole()
    {
        string codes = string.Concat(Enumerable.Repeat("1;", 500_000));

        Assert.AreEqual(FzfAnsiState.None with { Attributes = A.Bold }, FzfAnsiState.None.AfterLine($"\u001b[{codes}1m"));
        Assert.AreEqual(FzfAnsiState.None, FzfAnsiState.None.AfterLine($"\u001b[{codes}"));
    }

    [TestMethod]
    public void NullText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfAnsiState.None.After(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfAnsiState.None.AfterLine(null!));
    }

    private static CellStyle StyleAfter(string sequences)
    {
        FzfAnsiState state = FzfAnsiState.None;
        foreach (Match sequence in FzfAnsiEscapes.In(sequences))
        {
            state = state.After(sequence.Value);
        }

        return state.Over(CellStyle.Default, true);
    }

    private static TerminalColour Default => TerminalColour.Default;

    private static TerminalColour Ansi(byte index) => TerminalColour.FromAnsi(index);

    private static CellStyle Style(TerminalColour foreground, A attributes = A.None) => new(foreground, TerminalColour.Default, attributes);

    private static CellStyle Style(TerminalColour foreground, TerminalColour background, A attributes = A.None) => new(foreground, background, attributes);
}
