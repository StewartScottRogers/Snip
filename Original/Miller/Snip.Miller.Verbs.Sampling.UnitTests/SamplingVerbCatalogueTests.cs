using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Sampling;

[TestClass]
public sealed class SamplingVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(SamplingVerbCatalogue.Verbs.Count, SamplingVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in SamplingVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
