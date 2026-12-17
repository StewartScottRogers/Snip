using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins <c>max(counts, key=counts.get)</c> over a Python dict of counts, as <c>csv.Sniffer</c> uses it.</summary>
[TestClass]
public sealed class OrderedCounterTests
{
    [TestMethod]
    public void MaxKey_LaterKeyCountedMore_PicksIt()
    {
        OrderedCounter counter = new();
        counter.Increment("a");
        counter.Increment("b");
        counter.Increment("b");

        Assert.AreEqual("b", counter.MaxKey());
        Assert.AreEqual(2, counter.CountOf("b"));
    }

    [TestMethod]
    public void MaxKey_Tie_PicksTheFirstCounted()
    {
        OrderedCounter counter = new();
        counter.Increment("b");
        counter.Increment("a");

        Assert.AreEqual("b", counter.MaxKey());
        Assert.IsTrue(counter.Any);
    }
}
