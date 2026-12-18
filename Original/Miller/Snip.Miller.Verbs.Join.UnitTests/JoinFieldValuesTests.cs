using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

[TestClass]
public sealed class JoinFieldValuesTests
{
    [TestMethod]
    public void TryReadPairable_EveryFieldPresent_GivesValuesInJoinOrder()
    {
        bool pairable = JoinFieldValues.TryReadPairable(Dkvp.Parse("a=1,b=2"), ["b", "a"], false, out IReadOnlyList<MillerValue> values);

        Assert.IsTrue(pairable);
        CollectionAssert.AreEqual(new[] { "2", "1" }, values.Select(value => value.OutputText).ToArray());
    }

    [TestMethod]
    public void TryReadPairable_FieldMissing_IsFalse()
    {
        Assert.IsFalse(JoinFieldValues.TryReadPairable(Dkvp.Parse("a=1"), ["a", "b"], false, out _));
    }

    [TestMethod]
    public void TryReadPairable_EmptyField_IsFalseOnlyWithIgnoreEmpty()
    {
        Assert.IsTrue(JoinFieldValues.TryReadPairable(Dkvp.Parse("a="), ["a"], false, out _));
        Assert.IsFalse(JoinFieldValues.TryReadPairable(Dkvp.Parse("a="), ["a"], true, out _));
        Assert.IsTrue(JoinFieldValues.TryReadPairable(Dkvp.Parse("a=1"), ["a"], true, out _));
    }

    /// <summary>Measured: joining <c>{"x":"1,2","y":"3"}</c> with <c>{"x":"1","y":"2,3"}</c> on <c>-j x,y</c> pairs them.</summary>
    [TestMethod]
    public void GroupingKey_JoinsTextsWithCommas()
    {
        string left = JoinFieldValues.GroupingKey([MillerValue.FromString("1,2"), MillerValue.FromString("3")]);
        string right = JoinFieldValues.GroupingKey([MillerValue.FromString("1"), MillerValue.FromString("2,3")]);

        Assert.AreEqual("1,2,3", left);
        Assert.AreEqual(left, right);
    }

    [TestMethod]
    public void CompareLexically_ComparesTextsNotNumbers()
    {
        Assert.AreEqual(1, JoinFieldValues.CompareLexically([MillerValue.InferFromText("9")], [MillerValue.InferFromText("10")]));
        Assert.AreEqual(-1, JoinFieldValues.CompareLexically([MillerValue.InferFromText("1")], [MillerValue.InferFromText("1.0")]));
        Assert.AreEqual(0, JoinFieldValues.CompareLexically([MillerValue.InferFromText("a"), MillerValue.InferFromText("b")], [MillerValue.InferFromText("a"), MillerValue.InferFromText("b")]));
        Assert.AreEqual(-1, JoinFieldValues.CompareLexically([MillerValue.InferFromText("a"), MillerValue.InferFromText("b")], [MillerValue.InferFromText("a"), MillerValue.InferFromText("c")]));
        Assert.AreEqual(0, JoinFieldValues.CompareLexically([], []));
    }

    [TestMethod]
    public void CompareLexically_ComparesUtf8Bytes()
    {
        Assert.AreEqual(-1, JoinFieldValues.CompareLexically([MillerValue.FromString("\uFFFD")], [MillerValue.FromString("\U0001F600")]));
    }
}
