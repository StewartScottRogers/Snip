namespace Snip.Jq.Json.Values;

[TestClass]
public sealed class JqValueTests
{
    [TestMethod]
    public void Kind_EachValue_IsItsKind()
    {
        JqValue[] values = [JqValue.Null, JqValue.True, new JqNumber(1), new JqString("a"), new JqArray([]), new JqObject([])];

        JqValueKind[] kinds = [.. values.Select(value => value.Kind)];

        CollectionAssert.AreEqual(new[] { JqValueKind.Null, JqValueKind.Boolean, JqValueKind.Number, JqValueKind.String, JqValueKind.Array, JqValueKind.Object }, kinds);
    }

    [TestMethod]
    public void TrueAndFalse_HoldTheirBooleans()
    {
        Assert.IsTrue(JqValue.True.Value);
        Assert.IsFalse(JqValue.False.Value);
    }

    [TestMethod]
    public void StringAndArray_KeepWhatTheyAreGiven()
    {
        JqArray array = new([JqValue.Null, new JqString("x")]);

        Assert.HasCount(2, array.Elements);
        Assert.AreEqual("x", ((JqString)array.Elements[1]).Value);
    }

    [TestMethod]
    public void Constructors_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqString(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqArray(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqObject(null!));
    }
}
