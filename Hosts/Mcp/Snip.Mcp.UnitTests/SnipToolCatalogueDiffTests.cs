using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary><c>snip_diff</c>: the MCP server compares files and only reads them.</summary>
[TestClass]
public sealed class SnipToolCatalogueDiffTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void CallTool_Diff_ComparesTwoFilesAndLeavesTheFolderAsItWas()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-mcp-diff-");
        try
        {
            string old = Path.Combine(directory.FullName, "old");
            string @new = Path.Combine(directory.FullName, "new");
            File.WriteAllText(old, "1\n");
            File.WriteAllText(@new, "2\n");
            JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(new[] { old, @new })}}}""");

            SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_diff", call, TestContext.CancellationToken);

            Assert.AreEqual(new SnipToolResult(1, "1c1\n< 1\n---\n> 2\n", string.Empty, IsError: false), result);
            Assert.AreEqual(2, directory.GetFileSystemInfos().Length);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
