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
    public void Ported_EachVerbIsOneOfMillersAndKnowsItsName()
    {
        foreach ((string name, IMillerVerb verb) in MillerVerbCatalogue.Ported)
        {
            Assert.Contains(name, MillerVerbCatalogue.MillerVerbNames);
            Assert.AreEqual(name, verb.Name);
        }

        Assert.HasCount(27, MillerVerbCatalogue.Ported);
    }
}
