using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary><c>disk</c> without <c>-p</c> through the MCP server's tool: the progress line is for a terminal alone (ADR-0414).</summary>
[TestClass]
public sealed class SnipToolCatalogueDiskProgressTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void CallTool_DiskWithoutNoProgress_ReturnsOnlyTheListing()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-mcp-");
        try
        {
            string config = Path.Join(directory.FullName, "empty.yaml");
            string scanned = directory.CreateSubdirectory("t").FullName;
            File.WriteAllText(config, string.Empty);
            File.WriteAllBytes(Path.Join(scanned, "f"), new byte[10]);
            string arguments = JsonSerializer.Serialize(new[] { "-na", "--no-prefix", "--config-file", config, scanned });

            SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects)
                .CallTool("snip_disk", JsonElement.Parse($$"""{"arguments":{{arguments}}}"""), TestContext.CancellationToken);

            Assert.AreEqual(new SnipToolResult(0, "         10 f\n", string.Empty, IsError: false), result);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
