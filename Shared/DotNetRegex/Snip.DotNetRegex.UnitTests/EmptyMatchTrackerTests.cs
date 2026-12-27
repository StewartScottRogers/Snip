namespace Snip.DotNetRegex;

/// <summary><see cref="EmptyMatchTracker"/>: whether the last piece can match no text.</summary>
[TestClass]
public sealed class EmptyMatchTrackerTests
{
    [TestMethod]
    [DataRow("*", true)]
    [DataRow("??", true)]
    [DataRow("{0,3}", true)]
    [DataRow("+", false)]
    [DataRow("{2}", false)]
    public void Repeat_PieceThatTakesText_MayBeEmptyWhenItMayBeLeftOut(string quantifier, bool expected)
    {
        EmptyMatchTracker tracker = new();
        tracker.Piece(false);

        tracker.Repeat(quantifier);

        Assert.AreEqual(expected, tracker.LastMayBeEmpty);
    }

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(false, true, true)]
    [DataRow(true, false, true)]
    public void Close_GroupWithTwoAlternatives_MayBeEmptyWhenOneMay(bool first, bool second, bool expected)
    {
        EmptyMatchTracker tracker = new();
        tracker.Open(false);
        tracker.Piece(first);
        tracker.Bar();
        tracker.Piece(second);

        tracker.Close();

        Assert.AreEqual(expected, tracker.LastMayBeEmpty);
    }

    [TestMethod]
    public void Close_GroupThatMayBeEmptyWhateverIsInIt_MayBeEmpty()
    {
        EmptyMatchTracker tracker = new();
        tracker.Open(true);
        tracker.Piece(false);

        tracker.Close();

        Assert.IsTrue(tracker.LastMayBeEmpty);
    }
}
