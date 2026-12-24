using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>The arguments of a tool call are no command line, so a wildcard in them is a name like any other; only the snip executable expands it on Windows (ADR-0399).</summary>
[TestClass]
public sealed class SnipToolCatalogueWildcardTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void CallTool_DataWithAWildcard_TakesItAsAFileName()
    {
        string directory = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            string file = Path.Combine(directory, "in.dkvp");
            File.WriteAllText(file, "a=1\n");
            string pattern = Path.Combine(directory, "*.dkvp");

            Assert.AreEqual(new SnipToolResult(0, "a=1\n", string.Empty, IsError: false), this.CallData("cat", file));
            SnipToolResult result = this.CallData("cat", pattern);

            Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
            StringAssert.StartsWith(result.StandardError, $"mlr: open {pattern}: ");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private SnipToolResult CallData(params string[] arguments)
    {
        JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(arguments)}}}""");
        return new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_data", call, this.TestContext.CancellationToken)!;
    }
}
