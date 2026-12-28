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

    [TestMethod]
    public void Text_Colours_AreNamedAsWorking()
    {
        string text = MillerAiHelp.Text([]);
        string unported = text[text.IndexOf("- Not yet ported", StringComparison.Ordinal)..text.IndexOf("Verbs ported", StringComparison.Ordinal)];

        Assert.DoesNotContain("`-C`", unported);
        foreach (string name in new[] { "`-C`", "`-M`", "`--key-color`", "`MLR_ALWAYS_COLOR`", "`NO_COLOR`", "`MLR_KEY_COLOR`" })
        {
            StringAssert.Contains(text, name);
        }
    }

    [TestMethod]
    public void Text_UsvAndAsv_AreNamedAsWorkingFlags()
    {
        string text = MillerAiHelp.Text([]);
        string[] unported = [.. text.Split('\n').Where(line => line.Contains("ot yet ported", StringComparison.Ordinal))];

        foreach (string name in new[] { "`--iusv`", "`--ousv`", "`--usv`", "`--iasv`", "`--oasv`", "`--asv`" })
        {
            StringAssert.Contains(text, name);
        }

        Assert.IsFalse(unported.Any(line => line.Contains("usv", StringComparison.OrdinalIgnoreCase) || line.Contains("asv", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void Text_ZstdInput_IsNamedAsWorking()
    {
        string text = MillerAiHelp.Text([]);

        StringAssert.Contains(text, "`--bz2in` and `--zstdin`");
        StringAssert.Contains(text, "`.bz2` or `.zst` is decompressed");
        Assert.DoesNotContain("Not yet ported (exit 2): `--zstdin`", text);
    }

    private static string[] VerbList(MillerCommand command) =>
        command.AiHelp.Split('\n').Single(line => line.StartsWith("Verbs ported: ", StringComparison.Ordinal))["Verbs ported: ".Length..].TrimEnd('\r', '.').Split(", ");
}
