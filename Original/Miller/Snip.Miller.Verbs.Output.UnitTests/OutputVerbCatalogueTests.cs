namespace Snip.Miller.Verbs.Output;

[TestClass]
public sealed class OutputVerbCatalogueTests
{
    [TestMethod]
    public void Verbs_AreSplitAndTeeWithTheirOwnUsage()
    {
        CollectionAssert.AreEqual(new[] { "split", "tee" }, OutputVerbCatalogue.Verbs.Select(entry => entry.Name).ToArray());
        foreach (OutputVerbEntry entry in OutputVerbCatalogue.Verbs)
        {
            StringAssert.StartsWith(entry.Usage, $"Usage: mlr {entry.Name} [options] {{filename}}\nOptions:\n");
            Assert.EndsWith(".\n", entry.Usage);
        }
    }

    [TestMethod]
    public void OutputVerbStoppedException_WithoutText_StillEndsItsLine()
    {
        Assert.AreEqual("mlr: stopped.\n", new OutputVerbStoppedException().StandardErrorText);
        Assert.AreEqual(1, new OutputVerbStoppedException().ExitCode);
    }
}
