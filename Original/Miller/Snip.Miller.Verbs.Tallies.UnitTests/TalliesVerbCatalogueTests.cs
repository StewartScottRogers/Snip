using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Tallies;

[TestClass]
public sealed class TalliesVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(TalliesVerbCatalogue.Verbs.Count, TalliesVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in TalliesVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
