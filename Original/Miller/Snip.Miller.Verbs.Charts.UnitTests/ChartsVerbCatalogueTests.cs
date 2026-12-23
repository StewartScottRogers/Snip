using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Charts;

[TestClass]
public sealed class ChartsVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(ChartsVerbCatalogue.Verbs.Count, ChartsVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in ChartsVerbCatalogue.Verbs)
        {
            Assert.Contains($"Usage: mlr {entry.Name} [options]\n", entry.Usage);
        }
    }
}
