namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class ReshapeVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_All_AreTheSixReshapeVerbs()
    {
        string names = string.Join(',', ReshapeVerbCatalogue.Verbs.Select(verb => verb.Name));

        Assert.AreEqual("fill-down,fill-empty,nest,reshape,sec2gmt,unsparsify", names);
    }

    [TestMethod]
    public void Find_UnknownVerb_GivesNull()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("cat");

        Assert.IsNull(entry);
    }
}
