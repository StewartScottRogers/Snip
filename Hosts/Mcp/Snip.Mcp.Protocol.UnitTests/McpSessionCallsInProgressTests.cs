using System.IO.Pipelines;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp.Protocol;

/// <summary>The most tool calls in progress at once (ADR-0348).</summary>
[TestClass]
public sealed class McpSessionCallsInProgressTests(TestContext testContext)
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task RunAsync_MoreToolCallsThanMayBeInProgress_RefusesOnlyThoseAndAnswersACallMadeAfterwards()
    {
        await using Client client = new(CreateTool(), testContext.CancellationToken);
        for (int id = 1; id <= McpSession.MaximumCallsInProgress + 1; id++)
        {
            await client.SendAsync(CreateCall(id));
        }

        JsonElement refused = await client.ReadAsync();
        await client.SendAsync("""{"jsonrpc":"2.0","id":"ping","method":"ping"}""");
        JsonElement pong = await client.ReadAsync();
        _release.SetResult();
        for (int call = 1; call <= McpSession.MaximumCallsInProgress; call++)
        {
            Assert.IsFalse((await client.ReadAsync()).GetProperty("result").GetProperty("isError").GetBoolean());

            // One answer read makes room for one more call at once.
            await client.SendAsync(CreateCall(100 + call));
        }

        for (int call = 1; call <= McpSession.MaximumCallsInProgress; call++)
        {
            Assert.IsFalse((await client.ReadAsync()).GetProperty("result").GetProperty("isError").GetBoolean());
        }

        Assert.AreEqual(
            """{"jsonrpc":"2.0","id":17,"result":{"content":[{"text":"The call was not started: 16 tool calls are in progress, the most at once. Call again when one of them has been answered.","type":"text"}],"isError":true}}""",
            refused.GetRawText());
        Assert.AreEqual("ping", pong.GetProperty("id").GetString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task RunAsync_CancelledToolCallsHaveEnded_MakeRoomForOthers()
    {
        await using Client client = new(CreateTool(), testContext.CancellationToken);
        for (int id = 1; id <= McpSession.MaximumCallsInProgress; id++)
        {
            await client.SendAsync(CreateCall(id));
            await client.SendAsync($$$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{{id}}}}}""");
        }

        _release.SetResult();
        JsonElement response;
        int nextId = 100;
        do
        {
            // The cancelled calls end on their own threads, so the first ones may still be refused.
            await client.SendAsync(CreateCall(nextId++));
            response = await client.ReadAsync();
        }
        while (response.GetProperty("result").GetProperty("isError").GetBoolean());

        Assert.AreEqual("done", response.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString());
    }

    private static string CreateCall(int id) => $$$"""{"jsonrpc":"2.0","id":{{{id}}},"method":"tools/call","params":{"name":"waiting"}}""";

    private FakeMcpTool CreateTool() => new("waiting", async (_, cancellationToken) =>
    {
        await _release.Task.WaitAsync(cancellationToken);
        return FakeMcpTool.CreateTextResult("done");
    });

    /// <summary>A client connected to a running session through two pipes.</summary>
    private sealed class Client : IAsyncDisposable
    {
        private readonly Pipe _requests = new();
        private readonly Pipe _responses = new();
        private readonly CancellationToken _cancellationToken;
        private readonly StreamReader _reader;
        private readonly Task _session;

        public Client(IMcpTool tool, CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
            _reader = new StreamReader(_responses.Reader.AsStream());
            _session = new McpSession(new McpServerInfo("snip-mcp", "1.2.3"), [tool], _requests.Reader.AsStream(), _responses.Writer.AsStream()).RunAsync(cancellationToken);
        }

        public async Task SendAsync(string message) => await _requests.Writer.WriteAsync(Encoding.UTF8.GetBytes(message + "\n"), _cancellationToken);

        public async Task<JsonElement> ReadAsync() => JsonElement.Parse((await _reader.ReadLineAsync(_cancellationToken))!);

        public async ValueTask DisposeAsync()
        {
            await _requests.Writer.CompleteAsync();
            await _session;
            _reader.Dispose();
        }
    }
}
