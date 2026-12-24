using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>Windows drops a dot at the end of a name, so <c>a.</c> would open <c>a</c>, and a file without a copy be reported as one (ADR-0382).</summary>
[TestClass]
public sealed class SnipToolCatalogueExactFileNameTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void CallTool_DuplicatesOfNamesThatDifferByADot_ReadsEachFile()
    {
        string directory = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            File.WriteAllText($@"\\?\{directory}\a", "one-1");
            File.WriteAllText($@"\\?\{directory}\a.", "two-2");
            SnipToolResult noCluster = new(0, string.Empty, string.Empty, IsError: false);

            Assert.AreEqual(noCluster, CallDuplicates(string.Empty, "-r", directory));
            Assert.AreEqual(noCluster, CallDuplicates(string.Empty, $"{directory}/a", $"{directory}/a."));
            Assert.AreEqual(noCluster, CallDuplicates($"{directory}/a\n{directory}/a.\n"));
        }
        finally
        {
            // Without the prefix, deleting "a." would delete "a" and leave "a." behind.
            Directory.Delete($@"\\?\{directory}", recursive: true);
        }
    }

    private SnipToolResult? CallDuplicates(string standardInput, params string[] arguments)
    {
        JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(arguments)}},"standardInput":{{JsonSerializer.Serialize(standardInput)}}}""");
        return new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_duplicates", call, TestContext.CancellationToken);
    }
}
