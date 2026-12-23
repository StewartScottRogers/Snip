using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfItemStretchesTests
{
    private static readonly CellStyle Plain = CellStyle.Default;
    private static readonly CellStyle Red = Plain with { Foreground = TerminalColour.FromAnsi(1) };
    private static readonly CellStyle Blue = Plain with { Foreground = TerminalColour.FromAnsi(4) };

    [TestMethod]
    public void Of_MatchPositionPastTheText_IsLeftOut()
    {
        FzfListItem item = new("ab") { MatchPositions = [1, 2, 7] };
        FzfRowPalette palette = new(Plain, Red, Plain, default, false, true);

        IReadOnlyList<FzfColourOffset> stretches = FzfItemStretches.Of(item, RunesOf("ab"), palette);

        CollectionAssert.AreEqual(new[] { new FzfColourOffset(1, 2, Red, true) }, stretches.ToArray());
    }

    [TestMethod]
    public void WithDimLineBreaks_NoLineBreak_GivesTheSameStretches()
    {
        FzfColourOffset[] stretches = [new(0, 2, Red, true)];

        Assert.AreSame(stretches, FzfItemStretches.WithDimLineBreaks(stretches, RunesOf("abc"), Plain));
    }

    [TestMethod]
    public void WithDimLineBreaks_InsideAndBetweenStretches_CutsAroundEachSign()
    {
        FzfColourOffset[] stretches = [new(1, 5, Red, true), new(6, 7, Blue, false)];

        IReadOnlyList<FzfColourOffset> cut = FzfItemStretches.WithDimLineBreaks(stretches, RunesOf("\rb\ncd\ne\n"), Plain);

        CollectionAssert.AreEqual(
            new[]
            {
                new FzfColourOffset(0, 1, Dimmed(Plain), false),
                new FzfColourOffset(1, 2, Red, true),
                new FzfColourOffset(2, 3, Dimmed(Red), true),
                new FzfColourOffset(3, 5, Red, true),
                new FzfColourOffset(5, 6, Dimmed(Plain), false),
                new FzfColourOffset(6, 7, Blue, false),
                new FzfColourOffset(7, 8, Dimmed(Plain), false),
            },
            cut.ToArray());
    }

    [TestMethod]
    public void WithDimLineBreaks_OverlappingStretches_DrawsEachRuneOnce()
    {
        FzfColourOffset[] stretches = [new(0, 3, Red, true), new(1, 2, Blue, true), new(2, 4, Blue, true)];

        IReadOnlyList<FzfColourOffset> cut = FzfItemStretches.WithDimLineBreaks(stretches, RunesOf("abcd\n"), Plain);

        CollectionAssert.AreEqual(
            new[] { new FzfColourOffset(0, 3, Red, true), new FzfColourOffset(3, 4, Blue, true), new FzfColourOffset(4, 5, Dimmed(Plain), false) },
            cut.ToArray());
    }

    private static CellStyle Dimmed(CellStyle style) => style with { Attributes = CellAttributes.Dim };

    private static Rune[] RunesOf(string text) => [.. text.EnumerateRunes()];
}
