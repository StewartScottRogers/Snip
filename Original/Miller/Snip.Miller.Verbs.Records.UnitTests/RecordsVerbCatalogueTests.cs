using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

[TestClass]
public sealed class RecordsVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(RecordsVerbCatalogue.Verbs.Count, RecordsVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in RecordsVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
