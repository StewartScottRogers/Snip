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

    [TestMethod]
    [DataRow(0)]
    [DataRow(31)]
    [DataRow(32)]
    [DataRow(100)]
    public void With_SetsAKeyInPlaceOrLastAndLeavesTheFirstAsItWas(int count)
    {
        JqObject original = new(Enumerable.Range(0, count).Select(number => Member($"k{number}", number)));

        JqObject added = original.With("new", new JqNumber(-1));
        JqObject changed = added.With("new", new JqNumber(-2)).With("k0", new JqNumber(-3));

        string[] keys = [.. original.Keys];
        Assert.AreEqual(count, original.Count);
        Assert.IsFalse(original.TryGetValue("new", out _));
        CollectionAssert.AreEqual((string[])[.. keys, "new"], added.Keys.ToArray());
        CollectionAssert.AreEqual(count == 0 ? (string[])["new", "k0"] : [.. keys, "new"], changed.Keys.ToArray());
        Assert.AreEqual(-1.0, Read(added, "new"));
        Assert.AreEqual(-2.0, Read(changed, "new"));
        Assert.AreEqual(-3.0, Read(changed, "k0"));
        Assert.AreEqual(count == 0 ? -1.0 : 0.0, Read(count == 0 ? added : original, count == 0 ? "new" : "k0"));
    }

    [TestMethod]
    [DataRow(0, 2)]
    [DataRow(31, 2)]
    [DataRow(32, 4)]
    [DataRow(32, 5)]
    [DataRow(100, 2)]
    public void WithMembersOf_SetsThemInPlaceOrLastAndLeavesBothAsTheyWere(int count, int added)
    {
        JqObject first = new(Enumerable.Range(0, count).Select(number => Member($"k{number}", number)));
        JqObject second = new(Enumerable.Range(0, added).Select(number => Member(number == 0 ? "k0" : $"n{number}", -number - 1)));

        JqObject combined = first.WithMembersOf(second);

        string[] expected = [.. first.Keys.Union(second.Keys)];
        CollectionAssert.AreEqual(expected, combined.Keys.ToArray());
        Assert.AreEqual(-1.0, Read(combined, "k0"));
        Assert.AreEqual(-2.0, Read(combined, "n1"));
        Assert.AreEqual(count, first.Count);
        Assert.IsFalse(first.TryGetValue("n1", out _));
        Assert.AreEqual(count == 0 ? -1.0 : 0.0, Read(count == 0 ? second : first, "k0"));
        Assert.AreEqual(added, second.Count);
    }

    private static double Read(JqObject value, string key)
    {
        Assert.IsTrue(value.TryGetValue(key, out JqValue? member));
        return ((JqNumber)member).Value;
    }

    private static KeyValuePair<string, JqValue> Member(string key, double value)
    {
        return new KeyValuePair<string, JqValue>(key, new JqNumber(value));
    }
}
