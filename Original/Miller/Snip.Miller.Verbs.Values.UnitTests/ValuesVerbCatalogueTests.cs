using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

[TestClass]
public sealed class ValuesVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(ValuesVerbCatalogue.Verbs.Count, ValuesVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in ValuesVerbCatalogue.Verbs)
        {
            Assert.MatchesRegex($"^Usage: mlr {entry.Name}[ ,]", entry.Usage);
        }
    }
}
