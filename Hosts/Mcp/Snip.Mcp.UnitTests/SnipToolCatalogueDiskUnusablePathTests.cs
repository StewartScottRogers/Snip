using System.Text.Json;
using Snip.Composition;

namespace Snip.Mcp;

/// <summary>A path that no file can have, among the options of <c>disk</c> through the MCP server: an answer, and no file touched.</summary>
[TestClass]
public sealed class SnipToolCatalogueDiskUnusablePathTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-f")]
    [DataRow("-X")]
    [DataRow("-o")]
    [DataRow("--db")]
    [DataRow("--read-from-storage --db")]
    public void CallTool_NulAfterTheNameOfAFile_AnswersAnErrorAndKeepsTheFile(string options)
    {
        string directory = Directory.CreateTempSubdirectory("snip-mcp-").FullName;
        try
        {
            string kept = Path.Join(directory, "kept");
            File.WriteAllText(kept, "kept");
            string[] arguments = ["-np", "--config-file", "none.yaml", .. options.Split(' '), kept + "\0x", directory];
            JsonElement call = JsonElement.Parse($$"""{"arguments":{{JsonSerializer.Serialize(arguments)}}}""");

            SnipToolResult? result = new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects).CallTool("snip_disk", call, TestContext.CancellationToken);

            Assert.AreNotEqual(0, result!.ExitCode);
            Assert.AreNotEqual(string.Empty, result.StandardError);
            Assert.DoesNotContain("Exception", result.StandardError);
            Assert.AreEqual("kept", File.ReadAllText(kept));
            Assert.HasCount(1, Directory.GetFileSystemEntries(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
