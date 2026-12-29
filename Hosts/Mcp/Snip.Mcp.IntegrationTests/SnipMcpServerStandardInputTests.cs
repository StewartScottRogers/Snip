using System.Text.Json;

namespace Snip.Mcp;

/// <summary>What the built <c>snip-mcp</c> gives a command as standard input, which is never its own, the protocol stream (ADR-0582).</summary>
[TestClass]
public sealed class SnipMcpServerStandardInputTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_SearchWithLeftOutEmptyAndDashStandardInput_ReadsTheFolderOnlyWhenLeftOutAndNeverItsOwnInput()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-mcp-input-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(folder.FullName, "file"), "TODO\n", TestContext.CancellationToken);
            using McpServerProcess server = McpServerProcess.StartIn(folder.FullName, TestContext.CancellationToken);

            JsonElement leftOut = await server.RequestAsync(McpServerProcess.CreateCall(1, "snip_search", """{"arguments":["--no-filename","TODO"]}"""));
            JsonElement empty = await server.RequestAsync(McpServerProcess.CreateCall(2, "snip_search", """{"arguments":["TODO"],"standardInput":""}"""));
            JsonElement dash = await server.RequestAsync(McpServerProcess.CreateCall(3, "snip_search", """{"arguments":["jsonrpc","-"]}"""));
            int exitCode = await server.EndInputAsync();

            Assert.AreEqual((0, "TODO\n"), AnswerOf(leftOut));
            Assert.AreEqual((1, string.Empty), AnswerOf(empty));
            Assert.AreEqual((1, string.Empty), AnswerOf(dash));
            Assert.AreEqual(0, exitCode);
        }
        finally
        {
            await DeleteOnceFreeAsync(folder);
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_ListWithNoFile_ListsItsFolderOnlyWhenStandardInputIsLeftOut()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-mcp-input-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(folder.FullName, "file"), "TODO\n", TestContext.CancellationToken);
            using McpServerProcess server = McpServerProcess.StartIn(folder.FullName, TestContext.CancellationToken);

            JsonElement leftOut = await server.RequestAsync(McpServerProcess.CreateCall(1, "snip_list", """{"arguments":["-1"]}"""));
            JsonElement empty = await server.RequestAsync(McpServerProcess.CreateCall(2, "snip_list", """{"arguments":["-1"],"standardInput":""}"""));
            int exitCode = await server.EndInputAsync();

            Assert.AreEqual((0, "file\n"), AnswerOf(leftOut));
            Assert.AreEqual((0, string.Empty), AnswerOf(empty));
            Assert.AreEqual(0, exitCode);
        }
        finally
        {
            await DeleteOnceFreeAsync(folder);
        }
    }

    private static (int ExitCode, string StandardOutput) AnswerOf(JsonElement result)
    {
        JsonElement content = result.GetProperty("structuredContent");
        return (content.GetProperty("exitCode").GetInt32(), content.GetProperty("standardOutput").GetString()!);
    }

    // The process the server keeps ready for a next call has the folder as its own, and ends a moment after the server.
    private async Task DeleteOnceFreeAsync(DirectoryInfo folder)
    {
        while (true)
        {
            try
            {
                folder.Delete(recursive: true);
                return;
            }
            catch (IOException) when (!TestContext.CancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.CancellationToken);
            }
        }
    }
}
