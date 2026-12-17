namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerRandomSourceTests
{
    [TestMethod]
    public void Draws_SeededRandom_StayInGosRanges()
    {
        MillerRandomSource source = new(new Random(195));

        for (int draw = 0; draw < 1000; draw++)
        {
            Assert.IsTrue(source.NextFloat64() is >= 0 and < 1);
            Assert.IsGreaterThanOrEqualTo(0L, source.NextInt63());
            _ = source.NextUInt32();
        }
    }

    [TestMethod]
    public void Draws_SameSeed_GiveTheSameSequence()
    {
        MillerRandomSource first = new(new Random(7));
        MillerRandomSource second = new(new Random(7));

        Assert.AreEqual(first.NextUInt32(), second.NextUInt32());
        Assert.AreEqual(first.NextFloat64(), second.NextFloat64());
        Assert.AreEqual(first.NextInt63(), second.NextInt63());
    }

    [TestMethod]
    public void Constructor_NullRandom_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerRandomSource(null!));
}
