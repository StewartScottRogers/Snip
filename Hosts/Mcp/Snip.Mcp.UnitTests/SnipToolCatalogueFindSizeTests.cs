using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary><c>find -S</c> through the MCP server's tool.</summary>
[TestClass]
public sealed class SnipToolCatalogueFindSizeTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void CallTool_FindWithSize_ListsOnlyFilesOfThatSize()
    {
        string directory = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            File.WriteAllBytes(Path.Join(directory, "small"), new byte[999]);
            File.WriteAllBytes(Path.Join(directory, "large"), new byte[1000]);
            JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(new[] { "-S", "+1k", "--path-separator", Path.DirectorySeparatorChar.ToString(), ".", directory })}}}""");

            SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_find", call, TestContext.CancellationToken);

            Assert.AreEqual(new SnipToolResult(0, Path.Join(directory, "large") + "\n", string.Empty, IsError: false), result);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
