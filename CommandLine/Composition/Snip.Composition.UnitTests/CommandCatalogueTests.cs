using Snip.Command.Abstractions;

namespace Snip.Composition;

[TestClass]
public sealed class CommandCatalogueTests
{
    [TestMethod]
    public void All_ListsTheTenPortsAndDiffOnceEach()
    {
        string[] names = CommandCatalogue.All.Select(command => command.Name).ToArray();

        CollectionAssert.AreEquivalent(
            new[] { "find", "search", "fuzzy", "duplicates", "disk", "list", "view", "csv", "json", "data", "diff" },
            names);
    }

    [TestMethod]
    public void All_EveryCommandIsDeferredUnderTheNameOfTheCommandItMakes()
    {
        foreach (ISnipCommand command in CommandCatalogue.All)
        {
            Assert.IsInstanceOfType<DeferredSnipCommand>(command, command.Name);
            Assert.AreEqual(command.Name, ((DeferredSnipCommand)command).Made.Name);
        }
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
    public void AllWithoutSideEffects_IsEveryCommandSayingItOnlyReads()
    {
        IReadOnlyList<ISnipCommand> limited = CommandCatalogue.AllWithoutSideEffects;

        CollectionAssert.AreEqual(CommandCatalogue.All.Select(command => command.Name).ToArray(), limited.Select(command => command.Name).ToArray());
        foreach (ISnipCommand command in limited)
        {
            StringAssert.Contains(command.Summary, "This tool only reads: it never writes a file or starts a program", command.Name);
        }

        StringAssert.Contains(limited.Single(command => command.Name == "csv").Summary, "never create or change a database file");
    }
}
