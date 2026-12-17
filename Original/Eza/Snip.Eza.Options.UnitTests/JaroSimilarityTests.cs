namespace Snip.Eza.Options;

[TestClass]
public sealed class JaroSimilarityTests
{
    [TestMethod]
    [DataRow("", "", 1.0)]
    [DataRow("", "a", 0.0)]
    [DataRow("a", "", 0.0)]
    [DataRow("abc", "xyz", 0.0)]
    [DataRow("nope", "ignore", 0.75)]
    [DataRow("martha", "marhta", 0.944444)]
    [DataRow("max", "maxdepth", 0.791667)]
    public void Compute_KnownPairs_GivesStrsimValue(string first, string second, double expected)
    {
        double similarity = JaroSimilarity.Compute(first, second);

        Assert.AreEqual(expected, similarity, 0.000001);
    }
}
