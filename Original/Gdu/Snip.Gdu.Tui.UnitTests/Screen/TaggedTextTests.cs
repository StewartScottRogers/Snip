namespace Snip.Gdu.Tui.Screen;

/// <summary>What becomes of the config file's colours in gdu's tags, as gdu 6.0.0 drew them in a pseudo-terminal.</summary>
[TestClass]
public sealed class TaggedTextTests
{
    private static readonly CellStyle Initial = new(TerminalColour.Palette(1), TerminalColour.Palette(4));

    [TestMethod]
    [DataRow("red", 9)]
    [DataRow("yellow", 11)]
    public void AppendTagged_ColourName_ChangesWhatFollows(string colour, int entry)
    {
        StyledText text = new TaggedText(Initial).Append("a").AppendTagged($"[{colour}::b]").Append("b").Text;

        Assert.AreEqual("ab", TextOf(text));
        Assert.AreEqual(Initial, text.Cells[0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(entry), Initial.Background, IsBold: true), text.Cells[1].Style);
    }

    [TestMethod]
    [DataRow("[#0a0B0c:orange:b]", 0x0A0B0C, 0xFFA500, true)]
    [DataRow("[#0a0B0c:#010203:-]", 0x0A0B0C, 0x010203, false)]
    [DataRow("[#0a0B0c:#010203::b]", 0x0A0B0C, 0x010203, false)]
    [DataRow("[#0a0B0c:#010203:bB]", 0x0A0B0C, 0x010203, false)]
    [DataRow("[#0a0B0c:#010203:bu:http://x]", 0x0A0B0C, 0x010203, true)]
    [DataRow("[#0a0B0c:#010203:b:-]", 0x0A0B0C, 0x010203, true)]
    public void AppendTagged_WholeTag_SetsBothColoursAndBold(string tag, int text, int background, bool isBold) =>
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(text), TerminalColour.Rgb(background), isBold), StyleAfter(tag));

    [TestMethod]
    public void AppendTagged_NameItDoesNotKnow_IsTheTerminalsOwnColour() =>
        Assert.AreEqual(new CellStyle(default, default, IsBold: true), StyleAfter("[nosuch:Red:b]"));

    [TestMethod]
    [DataRow("[red:blue:b][-:-:-]")]
    [DataRow("[:]")]
    [DataRow("[:::]")]
    [DataRow("[\"a region\"]")]
    public void AppendTagged_ResetsAndTagsWithoutAStyle_GiveTheStyleAtTheStart(string tags) => Assert.AreEqual(Initial, StyleAfter(tags));

    [TestMethod]
    [DataRow("[#12::b]")]
    [DataRow("[#12345g::b]")]
    [DataRow("[a b::b]")]
    [DataRow("[1abc::b]")]
    [DataRow("[red:a b:b]")]
    [DataRow("[red::x]")]
    [DataRow("[red:::-x]")]
    [DataRow("[\"r\"::b]")]
    [DataRow("[]")]
    [DataRow("[red")]
    [DataRow("no tag")]
    public void AppendTagged_NoValidTag_IsShownInTheStyleSoFar(string tag)
    {
        StyledText text = new TaggedText(Initial).AppendTagged(tag).Text;

        Assert.AreEqual(tag, TextOf(text));
        Assert.IsTrue(text.Cells.All(cell => cell.Style == Initial));
    }

    [TestMethod]
    [DataRow("[a[b::b]x", "[ax")]
    [DataRow("[red]hi[blue::b]x", "hix")]
    [DataRow("[x[]::b]", "[x]::b]")]
    public void AppendTagged_BracketsInsideTheColour_AreReadAsTviewReadsThem(string tagged, string shown) =>
        Assert.AreEqual(shown, TextOf(new TaggedText(Initial).AppendTagged(tagged).Text));

    [TestMethod]
    [DataRow("\e[31mX", "[[31mX::b]")]
    [DataRow("\e]0;title\a", "[]0;title::b]")]
    [DataRow("\u009B31m", "[31m::b]")]
    [DataRow("x\ny", "[xy::b]")]
    public void AppendTagged_ControlCharacters_AreNotShown(string colour, string shown) =>
        Assert.AreEqual(shown, TextOf(new TaggedText(Initial).AppendTagged($"[{colour}::b]").Text));

    [TestMethod]
    [DataRow("[a b")]
    [DataRow("[a")]
    [DataRow("[:::x")]
    public void AppendTagged_MoreThanAnyTerminalShows_IsCutOff(string repeated)
    {
        StyledText text = new TaggedText(Initial).AppendTagged(string.Concat(Enumerable.Repeat(repeated, 200_000))).Text;

        Assert.AreEqual(10_000, text.Width);
    }

    [TestMethod]
    public void AppendTagged_CountsTheTagsForWhereTviewCutsARowOff()
    {
        StyledText text = new TaggedText(Initial).AppendTagged("[red::b]").Append("abc").Text;

        Assert.AreEqual(3, text.Width);
        Assert.AreEqual("[red::b]ab".Length, text.PrintedBytes(2));
    }

    [TestMethod]
    public void Append_TextThatLooksLikeATag_IsShown() => Assert.AreEqual("[red]", TextOf(new TaggedText(Initial).Append("[red]").Text));

    private static CellStyle StyleAfter(string tags) => new TaggedText(Initial).AppendTagged(tags).Append("x").Text.Cells.Single().Style;

    private static string TextOf(StyledText text) => string.Concat(text.Cells.Select(cell => cell.Text));
}
