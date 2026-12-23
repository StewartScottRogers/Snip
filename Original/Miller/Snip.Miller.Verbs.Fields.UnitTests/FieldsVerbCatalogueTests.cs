using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Fields;

[TestClass]
public sealed class FieldsVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_EachIsListedOnceWithItsOwnUsage()
    {
        Assert.HasCount(FieldsVerbCatalogue.Verbs.Count, FieldsVerbCatalogue.Verbs.DistinctBy(entry => entry.Name));
        foreach (VerbEntry entry in FieldsVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} ");
        }
    }
}
