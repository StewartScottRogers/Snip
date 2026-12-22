using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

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
