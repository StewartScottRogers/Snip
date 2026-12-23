using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

[TestClass]
public sealed class NestingVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(NestingVerbCatalogue.Verbs.Count, NestingVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in NestingVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
