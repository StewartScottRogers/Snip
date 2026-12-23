using Snip.Miller.VerbWiring;

namespace Snip.Miller;

[TestClass]
public sealed class MillerAiHelpTests
{
    [TestMethod]
    public void Text_VerbList_IsTheVerbsGivenInMillersOrder()
    {
        StringAssert.Contains(MillerAiHelp.Text(["tac", "cat", "altkv"]), "\nVerbs ported: altkv, cat, tac.");
    }

    [TestMethod]
    public void AiHelp_VerbList_FollowsTheCatalogue()
    {
        FakeMillerSystem system = new();
        MillerCommand every = new(system.System);
        system.PortedVerbs.Remove("cat");
        MillerCommand withoutCat = new(system.System, system.PortedVerbs);

        Assert.AreSequenceEqual(MillerVerbCatalogue.Ported.Keys.Order(StringComparer.Ordinal), VerbList(every).Order(StringComparer.Ordinal));
        Assert.AreSequenceEqual(system.PortedVerbs.Keys.Order(StringComparer.Ordinal), VerbList(withoutCat).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("cat", VerbList(withoutCat));
    }

    [TestMethod]
    public void Text_FormatLists_AreTheFormatCatalogues()
    {
        string text = MillerAiHelp.Text([]);

        StringAssert.Contains(text, "Format names for `-i`: `box`, `csv`, ");
        StringAssert.Contains(text, "; for `-o`: `box`, `csv`, ");
    }

    private static string[] VerbList(MillerCommand command) =>
        command.AiHelp.Split('\n').Single(line => line.StartsWith("Verbs ported: ", StringComparison.Ordinal))["Verbs ported: ".Length..].TrimEnd('\r', '.').Split(", ");
}
