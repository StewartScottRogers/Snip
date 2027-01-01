namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class MillerVerbCatalogueTests
{
    [TestMethod]
    public void MillerVerbNames_AreMillersSeventyFourVerbs()
    {
        Assert.HasCount(74, MillerVerbCatalogue.MillerVerbNames);
        Assert.AreEqual("altkv", MillerVerbCatalogue.MillerVerbNames[0]);
    }

    [TestMethod]
    public void Ported_AreExactlyMillersVerbs() =>
        CollectionAssert.AreEquivalent(MillerVerbCatalogue.MillerVerbNames.ToArray(), MillerVerbCatalogue.Ported.Keys.ToArray());

    [TestMethod]
    public void Ported_EachVerbKnowsItsName()
    {
        foreach ((string name, IMillerVerb verb) in MillerVerbCatalogue.Ported)
        {
            Assert.AreEqual(name, verb.Name);
        }
    }
}
