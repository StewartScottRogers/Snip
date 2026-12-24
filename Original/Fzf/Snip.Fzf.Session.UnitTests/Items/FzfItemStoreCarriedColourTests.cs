using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Terminal.Ansi;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Session.Items;

/// <summary>
/// The colours a line leaves open under <c>--ansi</c>, carried into the lines after it. Measured with the pinned fzf 0.76.0
/// (96b2a980, linux_amd64) in a Linux container on a pseudo-terminal of 10 rows by 40 columns on 2026-12-23, each screen compared
/// cell by cell with the one <c>snip fuzzy</c> draws.
/// </summary>
[TestClass]
public sealed class FzfItemStoreCarriedColourTests
{
    private static readonly FzfAnsiState Red = FzfAnsiState.None with { Foreground = 1 };
    private static readonly FzfFilterSettings Ansi = new() { Ansi = true };
    private static readonly FzfFilterSettings AllFields = new() { Ansi = true, WithNth = [new FzfFieldRange(1, null)] };

    [TestMethod]
    public void AppendChunk_ALineThatLeavesAColourOpen_CarriesItUntilAReset()
    {
        FzfItemStore store = StoreOf(Ansi, "\e[31mred", "plain", "a\e[1mb", "c\e[mnone", "after");

        FzfAnsiState[] starts = [FzfAnsiState.None, Red, Red, Red with { Attributes = CellAttributes.Bold }, FzfAnsiState.None];
        CollectionAssert.AreEqual(starts, StartsOf(store));
    }

    [TestMethod]
    public void AppendChunk_WithoutAnsi_CarriesNothing() =>
        CollectionAssert.AreEqual(new[] { FzfAnsiState.None, FzfAnsiState.None }, StartsOf(StoreOf(new FzfFilterSettings(), "\e[31mred", "plain")));

    [TestMethod]
    public void AppendChunk_HeaderLines_CarryTheirColoursIntoTheCandidates() =>
        CollectionAssert.AreEqual(new[] { Red }, StartsOf(StoreOf(Ansi with { HeaderLines = 1 }, "\e[31mheader", "plain")));

    // printf '\033[41mx y\na b  \nc d  \ne  \nf \033[0m   \ng  \n' | fzf --ansi --with-nth=1.. -f "'d\ \ " prints "c d  "; so do
    // "'e\ \ " and "'f\ " their lines, while "'b\ ", "'f\ \ " and "'g\ " match nothing.
    [TestMethod]
    public void AppendChunk_WithNthAfterALineThatLeftABackgroundOpen_KeepsTheTrailingBlanksTheFilterKeeps()
    {
        string[] lines = ["\e[41mx y", "a b  ", "c d  ", "e  ", "f \e[0m   ", "g  "];

        FzfItemSnapshot snapshot = StoreOf(AllFields, lines).Snapshot();

        CollectionAssert.AreEqual(
            FzfFilterItemsOf(lines),
            snapshot.Candidates.Select(item => item.MatchText).ToArray());
        CollectionAssert.AreEqual(
            new[] { "x y", "a b", "c d  ", "e  ", "f ", "g" },
            snapshot.Candidates.Select(item => item.MatchText).ToArray());
    }

    [TestMethod]
    public void AppendChunk_AnyDivisionIntoChunks_GivesTheSameItems()
    {
        string[] lines = ["\e[31mone two", "three four", "five", "six \e[44mseven", "\e[", "eight nine", "\e[mten", "eleven"];
        foreach (FzfFilterSettings settings in new[] { Ansi, AllFields })
        {
            FzfSessionItem[] whole = [.. StoreOf(settings, lines).Snapshot().Candidates];
            for (int division = 0; division < 1 << (lines.Length - 1); division++)
            {
                FzfItemStore store = new(settings);
                int start = 0;
                for (int end = 1; end <= lines.Length; end++)
                {
                    if (end == lines.Length || ((division >> (end - 1)) & 1) == 1)
                    {
                        store.AppendChunk(Records(lines[start..end]));
                        start = end;
                    }
                }

                CollectionAssert.AreEqual(whole.Select(Drawn).ToArray(), store.Snapshot().Candidates.Select(Drawn).ToArray(), $"division {division}");
            }
        }
    }

    [TestMethod]
    public void AppendChunk_ANullRecord_LeavesTheCarriedColourAsItWas()
    {
        FzfItemStore store = StoreOf(Ansi, "\e[31mred");

        Assert.ThrowsExactly<ArgumentNullException>(() => store.AppendChunk([Encoding.UTF8.GetBytes("\e[mnone"), null!]));
        store.AppendChunk(Records("plain"));

        CollectionAssert.AreEqual(new[] { FzfAnsiState.None, Red }, StartsOf(store));
    }

    // fzf --ansi --with-nth=1 --bind='x:change-with-nth(2|1..)': the items read are built again, the first from no colour.
    [TestMethod]
    public void Change_WithNth_CarriesTheColoursAgainFromNone()
    {
        FzfItemStore store = StoreOf(AllFields, "one \e[31mtwo", "three four", "five six", "seven eight");

        store.Change(AllFields with { WithNth = [new FzfFieldRange(1, 1)] });
        CollectionAssert.AreEqual(Enumerable.Repeat(FzfAnsiState.None, 4).ToArray(), StartsOf(store));

        store.Change(AllFields with { WithNth = [new FzfFieldRange(2, 2)] });
        store.AppendChunk(Records("nine"));
        CollectionAssert.AreEqual(new[] { FzfAnsiState.None, Red, FzfAnsiState.None, Red, FzfAnsiState.None }, StartsOf(store));
    }

    [TestMethod]
    public void Change_HeaderLinesOnly_KeepsTheCarriedColour()
    {
        FzfItemStore store = StoreOf(Ansi, "\e[31mred", "plain");

        store.Change(Ansi with { HeaderLines = 1, WithNth = Ansi.WithNth });
        store.AppendChunk(Records("more"));

        CollectionAssert.AreEqual(new[] { Red, Red }, StartsOf(store));
    }

    // fzf --ansi --tail=2 --header-lines=1 --with-nth=1 --bind='x:change-with-nth(2|1..)' draws the last line in no colour.
    [TestMethod]
    public void Change_WithNthAfterTailDroppedRecords_CarriesNothingOverThem()
    {
        FzfFilterSettings settings = AllFields with { HeaderLines = 1, Tail = 1 };
        FzfItemStore store = StoreOf(settings, "\e[31mheader", "one", "two");
        CollectionAssert.AreEqual(new[] { Red }, StartsOf(store));

        store.Change(settings with { WithNth = [new FzfFieldRange(1, 1)] });

        CollectionAssert.AreEqual(new[] { FzfAnsiState.None }, StartsOf(store));
    }

    // printf '\033[31mred\nend\n' | fzf --ansi --bind="x:reload(printf 'one\ntwo\n')" draws one and two in red.
    [TestMethod]
    public void ForReload_AfterALineThatLeftAColourOpen_IsEmptyAndCarriesItOn()
    {
        FzfItemStore reloaded = StoreOf(Ansi, "\e[31mred", "end").ForReload();
        Assert.AreEqual(0, reloaded.Snapshot().ReadCount);

        reloaded.AppendChunk(Records("one", "two"));

        CollectionAssert.AreEqual(new[] { Red, Red }, StartsOf(reloaded));
        CollectionAssert.AreEqual(new[] { 0, 1 }, reloaded.Snapshot().Candidates.Select(item => item.Index).ToArray());
    }

    [TestMethod]
    public void AppendChunk_ManyLinesThatEachLeaveColoursOpen_CarryNoMoreThanOneState()
    {
        const int LineCount = 100_000;
        FzfItemStore store = new(AllFields);

        store.AppendChunk([.. Enumerable.Range(0, LineCount).Select(line => Encoding.UTF8.GetBytes($"\e[1;38;5;{line % 200};48;2;1;2;3ma \e]0;{line}\e"))]);

        IReadOnlyList<FzfSessionItem> items = store.Snapshot().Candidates;
        Assert.HasCount(LineCount, items);
        Assert.AreEqual(new FzfAnsiState((LineCount - 2) % 200, FzfAnsiState.RgbFlag | 0x010203, CellAttributes.Bold, FzfAnsiState.Unset), items[^1].ColourAtStart);
        Assert.IsLessThan(150, items.Max(item => item.ColoredText.Length));
    }

    private static string[] FzfFilterItemsOf(string[] lines)
    {
        FzfCarriedColour carried = FzfCarriedColour.None;
        return [.. lines.Select((line, index) => FzfFilterItem.CreateNext(index, Encoding.UTF8.GetBytes(line), AllFields, ref carried).Item.MatchText)];
    }

    private static FzfItemStore StoreOf(FzfFilterSettings settings, params string[] lines)
    {
        FzfItemStore store = new(settings);
        store.AppendChunk(Records(lines));
        return store;
    }

    private static FzfAnsiState[] StartsOf(FzfItemStore store) => [.. store.Snapshot().Candidates.Select(item => item.ColourAtStart)];

    private static (int Index, string MatchText, string ColoredText, FzfAnsiState ColourAtStart) Drawn(FzfSessionItem item) =>
        (item.Index, item.MatchText, item.ColoredText, item.ColourAtStart);

    private static byte[][] Records(params string[] lines) => [.. lines.Select(Encoding.UTF8.GetBytes)];
}
