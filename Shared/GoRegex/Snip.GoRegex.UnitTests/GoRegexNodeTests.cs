namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexNodeTests
{
    private static readonly GoRegexNode A = GoRegexNode.Class(GoRegexRuneSet.Single('a'));

    [TestMethod]
    [DataRow(10, 10, true)]
    [DataRow(1001, 1001, false)]
    [DataRow(2, -1, true)]
    public void IsWithinCopyLimit_OneCount_ComparesItWithTheLimit(int minimum, int maximum, bool expected)
    {
        Assert.AreEqual(expected, GoRegexNode.Repeat(A, minimum, maximum, greedy: true).IsWithinCopyLimit);
    }

    [TestMethod]
    public void IsWithinCopyLimit_NestedCountsOverTheLimit_IsFalse()
    {
        GoRegexNode inner = GoRegexNode.Repeat(A, 100, 100, greedy: true);
        GoRegexNode outer = GoRegexNode.Repeat(GoRegexNode.Capture(inner, 1), 0, -1, greedy: true);

        Assert.IsFalse(GoRegexNode.Repeat(outer, 11, 11, greedy: true).IsWithinCopyLimit);
        Assert.IsTrue(outer.IsWithinCopyLimit);
    }

    [TestMethod]
    public void IsWithinCopyLimit_ZeroCount_IgnoresWhatIsInside()
    {
        GoRegexNode zero = GoRegexNode.Repeat(GoRegexNode.Repeat(A, 1000, 1000, greedy: true), 0, 0, greedy: true);

        Assert.IsTrue(GoRegexNode.Repeat(zero, 1000, 1000, greedy: true).IsWithinCopyLimit);
    }

    [TestMethod]
    public void Alternate_Classes_AreOneClass()
    {
        GoRegexNode choice = GoRegexNode.Alternate([A, GoRegexNode.Class(GoRegexRuneSet.Single('b'))]);

        Assert.AreEqual(GoRegexNodeKind.Class, choice.Kind);
        CollectionAssert.AreEqual(new[] { ((int)'a', (int)'b') }, choice.Set.Ranges.ToArray());
    }

    [TestMethod]
    public void Concatenate_SequenceInASequence_JoinsIt()
    {
        GoRegexNode start = GoRegexNode.Assert(GoRegexAssertion.TextStart);

        GoRegexNode sequence = GoRegexNode.Concatenate([GoRegexNode.Concatenate([start, A]), A]);

        Assert.HasCount(3, sequence.Children);
    }

    [TestMethod]
    [DataRow(0, 0, nameof(GoRegexNodeKind.Empty))]
    [DataRow(1, 1, nameof(GoRegexNodeKind.Class))]
    [DataRow(2, 2, nameof(GoRegexNodeKind.Repetition))]
    public void Simplify_Count_DropsWhatRepeatsNothing(int minimum, int maximum, string expected)
    {
        Assert.AreEqual(expected, GoRegexNode.Repeat(A, minimum, maximum, greedy: true).Simplify().Kind.ToString());
    }

    [TestMethod]
    [DataRow(0, -1, true, 0, -1, true, true)]
    [DataRow(0, 1, true, 0, 1, true, true)]
    [DataRow(1, -1, false, 1, -1, false, true)]
    [DataRow(0, -1, true, 0, -1, false, false)]
    [DataRow(0, -1, true, 1, -1, true, false)]
    [DataRow(2, 3, true, 2, 3, true, false)]
    public void Simplify_RepetitionOfARepetition_IsOneWhenBothAreTheSame(int innerMinimum, int innerMaximum, bool innerGreedy, int minimum, int maximum, bool greedy, bool expected)
    {
        GoRegexNode inner = GoRegexNode.Repeat(A, innerMinimum, innerMaximum, innerGreedy);

        GoRegexNode simplified = GoRegexNode.Repeat(inner, minimum, maximum, greedy).Simplify();

        Assert.AreEqual(expected, simplified.Children[0].Kind == GoRegexNodeKind.Class);
    }

    [TestMethod]
    public void Simplify_RepeatedEmptyString_IsEmpty()
    {
        Assert.AreEqual(GoRegexNodeKind.Empty, GoRegexNode.Repeat(GoRegexNode.Empty, 0, -1, greedy: true).Simplify().Kind);
    }
}
