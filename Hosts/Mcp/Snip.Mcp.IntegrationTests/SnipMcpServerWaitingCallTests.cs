using System.Diagnostics;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>Calls of the built <c>snip-mcp</c> that name a pipe from which nothing comes (ADR-0459).</summary>
[TestClass]
public sealed class SnipMcpServerWaitingCallTests
{
    private const string Small = """{"arguments":["-n","1+1"]}""";

    // In the folder of the test: p has no writer, silent has one that writes nothing, and link leads to p.
    private static readonly (string Tool, string Arguments)[] s_waitingCalls =
    [
        ("snip_disk", """["-np","-f","p"]"""),
        ("snip_disk", """["-np","-X","p","d"]"""),
        ("snip_json", """[".","link"]"""),
        ("snip_data", """["--icsv","--ojson","cat","silent"]"""),
        ("snip_csv", """["csvcut","-c","1","p"]"""),
        ("snip_view", """["silent"]"""),
        ("snip_search", """["a","link"]"""),
        ("snip_search", """["-f","p","d"]"""),
    ];

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(180_000, CooperativeCancellation = true)]
    public async Task SnipMcp_MoreCallsThatWaitForAPipeThanItRunsAtOnce_AreAllAnsweredAndTheNextCallIsToo()
    {
        const int Calls = 17;
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-mcp-");
        try
        {
            folder.CreateSubdirectory("d");
            await CreatePipeAsync(Path.Join(folder.FullName, "p"));
            await CreatePipeAsync(Path.Join(folder.FullName, "silent"));
            File.CreateSymbolicLink(Path.Join(folder.FullName, "link"), "p");
            using FileStream silentWriter = new(Path.Join(folder.FullName, "silent"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            using McpServerProcess server = McpServerProcess.StartIn(folder.FullName, TestContext.CancellationToken);

            await server.SendAsync(string.Join('\n', Enumerable.Range(0, Calls).Select(CreateWaitingCall)));
            Dictionary<int, JsonElement> results = [];
            while (results.Count < Calls)
            {
                (int id, JsonElement result) = await server.ReadAnswerAsync();
                results.Add(id, result);
            }

            JsonElement next = await server.RequestAsync(McpServerProcess.CreateJsonCall(100, Small));

            foreach ((int id, JsonElement result) in results)
            {
                Assert.IsTrue(result.GetProperty("isError").GetBoolean(), result.GetRawText());
                StringAssert.Contains(result.GetRawText(), id < Calls - 1 ? "did nothing but wait for 30 seconds" : "16 tool calls are in progress");
            }

            Assert.AreEqual("2", next.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd());
            Assert.AreEqual(0, await server.EndInputAsync());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static string CreateWaitingCall(int id)
    {
        (string tool, string arguments) = s_waitingCalls[id % s_waitingCalls.Length];
        return McpServerProcess.CreateCall(id, tool, $$"""{"arguments":{{arguments}}}""");
    }

    private async Task CreatePipeAsync(string path)
    {
        using Process process = Process.Start("mkfifo", [path]);
        await process.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, process.ExitCode);
    }
}
