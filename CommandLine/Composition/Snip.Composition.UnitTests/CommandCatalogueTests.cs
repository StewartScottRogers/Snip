using Snip.Command.Abstractions;

namespace Snip.Composition;

[TestClass]
public sealed class CommandCatalogueTests
{
    [TestMethod]
    public void All_ListsTheTenPortsOnceEach()
    {
        string[] names = CommandCatalogue.All.Select(command => command.Name).ToArray();

        CollectionAssert.AreEquivalent(
            new[] { "find", "search", "fuzzy", "duplicates", "disk", "list", "view", "csv", "json", "data" },
            names);
    }

    [TestMethod]
    public void All_EveryCommandNamesItsUpstream()
    {
        foreach (ISnipCommand command in CommandCatalogue.All)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(command.Upstream.Name), command.Name);
        }
    }
}
