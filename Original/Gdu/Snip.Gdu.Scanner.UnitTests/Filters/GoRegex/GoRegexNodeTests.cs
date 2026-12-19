namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexNodeTests
{
    [TestMethod]
    public void Group_Alternatives_WritesThemJoined()
    {
        GoRegexNode group = GoRegexNode.Group([[GoRegexNode.Leaf("a"), GoRegexNode.Leaf("b")], []]);

        Assert.AreEqual("(?:ab|)", group.DotNet);
    }

    [TestMethod]
    [DataRow(10, 10, true)]
    [DataRow(1001, 1001, false)]
    [DataRow(2, -1, true)]
    public void RepeatIsValid_OneCount_ComparesItWithTheLimit(int minimum, int maximum, bool expected)
    {
        GoRegexNode repeat = GoRegexNode.Repeat(GoRegexNode.Leaf("a"), "{n}", minimum, maximum, counted: true);

        Assert.AreEqual(expected, repeat.RepeatIsValid(1000));
    }

    [TestMethod]
    public void RepeatIsValid_NestedCountsOverTheLimit_IsFalse()
    {
        GoRegexNode inner = GoRegexNode.Repeat(GoRegexNode.Leaf("a"), "{100}", 100, 100, counted: true);
        GoRegexNode outer = GoRegexNode.Repeat(GoRegexNode.Group([[inner]]), "*", 0, -1, counted: false);
        GoRegexNode counted = GoRegexNode.Repeat(outer, "{11}", 11, 11, counted: true);

        Assert.IsFalse(counted.RepeatIsValid(1000));
        Assert.IsTrue(outer.RepeatIsValid(1000));
    }

    [TestMethod]
    public void RepeatIsValid_ZeroCount_IgnoresWhatIsInside()
    {
        GoRegexNode inner = GoRegexNode.Repeat(GoRegexNode.Leaf("a"), "{1000}", 1000, 1000, counted: true);
        GoRegexNode zero = GoRegexNode.Repeat(inner, "{0}", 0, 0, counted: true);

        Assert.IsTrue(GoRegexNode.Repeat(zero, "{1000}", 1000, 1000, counted: true).RepeatIsValid(1000));
    }
}
