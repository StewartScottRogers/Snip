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

    [TestMethod]
    public void AllWithReadOnlyDatabaseFiles_IsAllWithAnotherCsvCommand()
    {
        ISnipCommand[] replaced = [.. CommandCatalogue.AllWithReadOnlyDatabaseFiles.Except(CommandCatalogue.All)];

        CollectionAssert.AreEqual(CommandCatalogue.All.Select(command => command.Name).ToArray(), CommandCatalogue.AllWithReadOnlyDatabaseFiles.Select(command => command.Name).ToArray());
        Assert.AreEqual("csv", replaced.Single().Name);
        StringAssert.Contains(replaced[0].Summary, "never create or change a database file");
    }
}
