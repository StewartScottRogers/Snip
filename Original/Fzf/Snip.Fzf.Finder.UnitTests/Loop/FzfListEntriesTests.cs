using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfListEntriesTests
{
    [TestMethod]
    public void Of_Nth_GivesTheRangesOfTheSearchedFieldsWithoutTrailingBlanks()
    {
        FzfAdvancedListItem entry = Entry("aé bb cc", "--nth=2");

        Assert.AreEqual(new FzfRuneRange(3, 5), entry.Item.NthRanges.Single());
        Assert.IsEmpty(entry.Fields);
    }

    [TestMethod]
    public void Of_FrozenFieldsWithADelimiter_GivesEachFieldAndItsDelimiter()
    {
        FzfAdvancedListItem entry = Entry("a::b::c", "--delimiter=::", "--freeze-left=1");

        CollectionAssert.AreEqual(
            new[] { new FzfItemField(new FzfRuneRange(0, 3), 2), new FzfItemField(new FzfRuneRange(3, 6), 2), new FzfItemField(new FzfRuneRange(6, 7), 0) },
            entry.Fields.ToArray());
    }

    [TestMethod]
    public void Of_FrozenFieldsWithoutADelimiter_CountsNoDelimiter()
    {
        FzfAdvancedListItem entry = Entry("a b", "--freeze-right=1");

        CollectionAssert.AreEqual(
            new[] { new FzfItemField(new FzfRuneRange(0, 2), 0), new FzfItemField(new FzfRuneRange(2, 3), 0) },
            entry.Fields.ToArray());
    }

    [TestMethod]
    [DataRow("--nth=1", false)]
    [DataRow("--nth=2..", false)]
    [DataRow("--nth=..2", false)]
    [DataRow("--exact", true)]
    [DataRow("--nth=..", true)]
    [DataRow("--nth=2,1..-1", true)]
    public void NthCoversWholeLine_WithoutNth_IsTrue(string option, bool expected) =>
        Assert.AreEqual(expected, new FzfListEntries(FinderRun.OptionsOf(option)).NthCoversWholeLine);

    // FzfFinderCarriedColourTests compares the same two inputs with the screens fzf 0.76.0 drew.
    [TestMethod]
    public void Plain_LinesAfterOneThatLeftAColourOpen_BeginInIt()
    {
        FzfListItem[] drawn = Drawn(["\e[31mred\e[44mblue", "plain", "a\e[0mb", "after"], "--ansi");

        CellStyle redOnBlue = new(TerminalColour.FromAnsi(1), TerminalColour.FromAnsi(4), CellAttributes.None);
        Assert.AreEqual(new FzfColourSpan(new FzfRuneRange(0, 5), redOnBlue), drawn[1].Colours.Single());
        Assert.AreEqual(new FzfColourSpan(new FzfRuneRange(0, 1), redOnBlue), drawn[2].Colours.Single());
        Assert.IsEmpty(drawn[3].Colours);
    }

    // With --with-nth the first field of a line of two or more starts from what the line before the previous one left open,
    // so the colour is gone from the second line and back on the third; a line of one field starts from the line before it.
    [TestMethod]
    public void Plain_WithNthLinesAfterOneThatLeftAColourOpen_BeginInWhatTheirFieldCountGives()
    {
        FzfListItem[] drawn = Drawn(["\e[31mone two", "three four", "five six", "seven", "eight nine"], "--ansi", "--with-nth=1..");

        CollectionAssert.AreEqual(new[] { true, false, true, true, true }, drawn.Select(item => item.Colours.Count > 0).ToArray());
        Assert.IsTrue(drawn.SelectMany(item => item.Colours).All(span => span.Style.Foreground == TerminalColour.FromAnsi(1)));
    }

    [TestMethod]
    [DataRow("a  ", "a", DisplayName = "Trimmed as the match text is")]
    [DataRow("a\e[41m  ", "a  ", DisplayName = "Under a background colour")]
    [DataRow("a \e[41m\e[K\e[m ", "a  ", DisplayName = "Filled to the end of the line")]
    public void Plain_WithNthTextThatEndsInBlanks_KeepsThoseFzfKeeps(string line, string expected) =>
        Assert.AreEqual(expected, Drawn([line], "--ansi", "--with-nth=1..").Single().Text);

    [TestMethod]
    [DataRow("\e[31")]
    [DataRow("\e]0;never ended")]
    [DataRow("\e")]
    public void Plain_ALineAfterOneThatEndsInsideASequence_IsDrawnAsItIs(string end)
    {
        FzfListItem next = Drawn(["a" + end, "mb\a"], "--ansi")[1];

        Assert.AreEqual("mb\a", next.Text);
        Assert.IsEmpty(next.Colours);
    }

    private static FzfListItem[] Drawn(string[] lines, params string[] arguments)
    {
        FzfOptions options = FinderRun.OptionsOf(arguments);
        FzfItemStore store = new(FzfFilterSettings.From(options));
        store.AppendChunk([.. lines.Select(Encoding.UTF8.GetBytes)]);
        return [.. store.Snapshot().Candidates.Select(new FzfListEntries(options).Plain)];
    }

    private static FzfAdvancedListItem Entry(string line, params string[] arguments)
    {
        FzfOptions options = FinderRun.OptionsOf(arguments);
        FzfItemStore store = new(FzfFilterSettings.From(options));
        store.AppendChunk([Encoding.UTF8.GetBytes(line)]);
        FzfSessionItem item = store.Snapshot().Candidates[0];
        FzfMatchedItem matched = new(item, null!, null);
        return new FzfListEntries(options).Of(matched, isSelected: false, FzfAdvancedListSettings.From(options, _ => null));
    }
}
