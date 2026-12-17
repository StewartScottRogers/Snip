namespace Snip.Jq.Json.Values;

[TestClass]
public sealed class JqObjectTests
{
    [TestMethod]
    public void Constructor_RepeatedKey_KeepsTheFirstPositionAndTheLastValue()
    {
        JqObject value = new([Member("a", 1), Member("b", 2), Member("a", 3)]);

        bool hasA = value.TryGetValue("a", out JqValue? a);
        bool hasC = value.TryGetValue("c", out JqValue? c);

        CollectionAssert.AreEqual(new[] { "a", "b" }, value.Keys.ToArray());
        Assert.AreEqual(2, value.Count);
        Assert.IsTrue(hasA);
        Assert.AreEqual(3.0, ((JqNumber)a!).Value);
        Assert.IsFalse(hasC);
        Assert.IsNull(c);
    }

    private static KeyValuePair<string, JqValue> Member(string key, double value)
    {
        return new KeyValuePair<string, JqValue>(key, new JqNumber(value));
    }
}
