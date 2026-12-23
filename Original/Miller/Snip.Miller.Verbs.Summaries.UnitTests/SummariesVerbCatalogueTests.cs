using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Summaries;

[TestClass]
public sealed class SummariesVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(SummariesVerbCatalogue.Verbs.Count, SummariesVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in SummariesVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
