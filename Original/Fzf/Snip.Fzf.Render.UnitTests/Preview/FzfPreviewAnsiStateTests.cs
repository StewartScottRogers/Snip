using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// <see cref="FzfPreviewAnsiState"/> and <see cref="FzfPreviewSgr"/> on the sequences measured on fzf 0.76.0: a preview of one letter
/// after each sequence, its cell's style read.
/// </summary>
[TestClass]
public sealed class FzfPreviewAnsiStateTests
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

        Assert.AreEqual(plain, FzfPreviewAnsiState.None.Over(plain, true));
        Assert.AreEqual(Style(Default, Ansi(4)), FzfPreviewAnsiState.None.After("\u001b[38;5;300m").Over(plain, true));
        Assert.AreEqual(Style(Ansi(3), Ansi(4), A.Bold), FzfPreviewAnsiState.None.After("\u001b[1;31m").Over(plain, false));
    }

    [TestMethod]
    [DataRow("\u001b[K", 4L)]
    [DataRow("\u001b[0K", 4L)]
    [DataRow("\u001b[1K", FzfPreviewAnsiState.Unset)]
    public void After_EraseToTheLinesEnd_FillsWithTheBackground(string sequence, long expected) =>
        Assert.AreEqual(expected, FzfPreviewAnsiState.None.After("\u001b[44m").After(sequence).LineBackground);

    private static CellStyle StyleAfter(string sequences)
    {
        FzfPreviewAnsiState state = FzfPreviewAnsiState.None;
        foreach (Match sequence in FzfPreviewEscapes.In(sequences))
        {
            state = state.After(sequence.Value);
        }

        return state.Over(CellStyle.Default, true);
    }
}
