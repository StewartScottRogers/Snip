using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfRowColoursTests
{
    private static readonly CellStyle Text = Style(Ansi(7));
    private static readonly CellStyle Match = Style(Ansi(108));
    private static readonly CellStyle NthText = Style(Ansi(7), A.Underline);

    [TestMethod]
    public void Of_NoColoursAndNoNth_GivesTheMatchesInTheMatchStyle()
    {
        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(new FzfListItem("abc"), [new FzfRuneRange(1, 2)], [], Palette());

        CollectionAssert.AreEqual(new[] { new FzfColourOffset(1, 2, Match, true) }, offsets.ToArray());
    }

    [TestMethod]
    public void Of_NthFieldWithColourAndMatch_SplitsWhereEitherChanges()
    {
        FzfListItem item = FzfListItem.FromAnsi("a\u001b[31mbcd\u001b[0me");

        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(item, [new FzfRuneRange(2, 3)], [new FzfRuneRange(0, 2)], Palette());

        CollectionAssert.AreEqual(
            new[]
            {
                new FzfColourOffset(0, 1, NthText, false),
                new FzfColourOffset(1, 2, Style(Ansi(1), A.Underline), false),
                new FzfColourOffset(2, 3, Match, true),
                new FzfColourOffset(3, 4, Style(Ansi(1)), false),
            },
            offsets.ToArray());
    }

    [TestMethod]
    public void Of_MatchWithoutForegroundOverColouredTextWithoutBackground_TakesTheTextsForeground()
    {
        FzfListItem item = FzfListItem.FromAnsi("\u001b[31mab");
        FzfRowPalette palette = Palette() with { Match = Style(Default) };

        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(item, [new FzfRuneRange(0, 1)], [], palette);

        Assert.AreEqual(Style(Ansi(1)), offsets[0].Style);
    }

    [TestMethod]
    public void Of_MatchWithoutForegroundOverBackgroundInNthField_KeepsTheTextsColoursWithTheNthAttributes()
    {
        FzfListItem item = FzfListItem.FromAnsi("\u001b[42mab");
        FzfRowPalette palette = Palette() with { Match = Style(Default) };

        IReadOnlyList<FzfColourOffset> offsets = FzfRowColours.Of(item, [new FzfRuneRange(0, 1)], [new FzfRuneRange(0, 2)], palette);

        Assert.AreEqual(Style(Ansi(7), Ansi(2), A.Italic), offsets[0].Style);
    }

    private static FzfRowPalette Palette() =>
        new(Text, Match, NthText, Options.Typed.Theme.FzfTextAttributes.Italic, StylesNth: true, Colored: true);
}
