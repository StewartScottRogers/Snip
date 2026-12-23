using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.BootstrapCi;

[TestClass]
public sealed class BootstrapCiVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(BootstrapCiVerbCatalogue.Verbs.Count, BootstrapCiVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in BootstrapCiVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
