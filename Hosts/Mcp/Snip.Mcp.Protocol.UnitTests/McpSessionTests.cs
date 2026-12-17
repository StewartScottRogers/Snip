using System.Text;
using System.Text.Json;

namespace Snip.Mcp.Protocol;

[TestClass]
public sealed class McpSessionTests(TestContext testContext)
{
    private const string Ping = """{"jsonrpc":"2.0","id":"ping","method":"ping"}""";

    private const string PingResponse = """{"jsonrpc":"2.0","id":"ping","result":{}}""";

    [TestMethod]
    [DataRow("2024-11-05", "2024-11-05")]
    [DataRow("2025-03-26", "2025-03-26")]
    [DataRow("2025-06-18", "2025-06-18")]
    [DataRow("2025-11-25", "2025-11-25")]
    [DataRow("1999-01-01", "2025-11-25")]
    public async Task RunAsync_Initialize_AnswersTheRequestedVersionOrTheLatest(string requested, string answered)
    {
        string[] responses = await AnswerAsync([], $$$"""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"{{{requested}}}"}}""");

        Assert.HasCount(1, responses);
        Assert.AreEqual(answered, JsonElement.Parse(responses[0]).GetProperty("result").GetProperty("protocolVersion").GetString());
    }

    [TestMethod]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"initialize"}""", -32602, "Invalid params: protocolVersion is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":1}}""", -32602, "Invalid params: protocolVersion is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"resources/list"}""", -32601, "Method not found: resources/list")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"tools/call"}""", -32602, "Invalid params: name is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":1}}""", -32602, "Invalid params: name is not a string.")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"nosuch"}}""", -32602, "Unknown tool: nosuch")]
    [DataRow("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"echo","arguments":[]}}""", -32602, "Invalid params: arguments is not an object.")]
    [DataRow("""{"jsonrpc":"2.0","id":1}""", -32600, "Invalid Request: method is not a string.")]
    public async Task RunAsync_RequestItCannotAnswer_WritesAnErrorWithItsIdAndGoesOn(string request, int code, string message)
    {
        string[] responses = await AnswerAsync([FakeMcpTool.CreateEcho()], request, Ping);

        Assert.AreSequenceEqual(
            [$$$"""{"jsonrpc":"2.0","id":1,"error":{"code":{{{code}}},"message":"{{{message}}}"}}""", PingResponse],
            responses);
    }

    [TestMethod]
    public async Task RunAsync_LineThatIsNotJson_WritesAnErrorWithNullIdAndGoesOn()
    {
        string[] responses = await AnswerAsync([], "not json", Ping);

        Assert.AreSequenceEqual(["""{"jsonrpc":"2.0","id":null,"error":{"code":-32700,"message":"Parse error"}}""", PingResponse], responses);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(""","arguments":null""")]
    public async Task RunAsync_ToolCallWithoutArguments_GivesTheToolAnEmptyObject(string arguments)
    {
        string[] responses = await AnswerAsync([FakeMcpTool.CreateEcho()], CreateCall("1", "echo", arguments));

        Assert.AreSequenceEqual(["""{"jsonrpc":"2.0","id":1,"result":{"content":[{"text":"{}","type":"text"}],"isError":false}}"""], responses);
    }

    [TestMethod]
    public async Task RunAsync_ToolReturnsStructuredContent_WritesIt()
    {
        FakeMcpTool tool = new("count", (_, _) => Task.FromResult(new McpToolResult([], IsError: true, JsonElement.Parse("""{"count":2}"""))));

        string[] responses = await AnswerAsync([tool], CreateCall("1", "count"));

        Assert.AreSequenceEqual(["""{"jsonrpc":"2.0","id":1,"result":{"content":[],"isError":true,"structuredContent":{"count":2}}}"""], responses);
    }

    [TestMethod]
    public async Task RunAsync_ToolThrows_WritesAToolErrorResult()
    {
        FakeMcpTool tool = new("broken", (_, _) => throw new IOException("disk gone"));

        string[] responses = await AnswerAsync([tool], CreateCall("1", "broken"));

        Assert.AreSequenceEqual(
            ["""{"jsonrpc":"2.0","id":1,"result":{"content":[{"text":"The tool broken threw IOException: disk gone","type":"text"}],"isError":true}}"""],
            responses);
    }

    [TestMethod]
    public async Task RunAsync_ToolCallCancelled_WritesNoResponseForIt()
    {
        FakeMcpTool tool = new("slow", WaitForCancellationAsync);

        string[] responses = await AnswerAsync([tool], CreateCall("1", "slow"), CreateCancellation("1"), Ping);

        Assert.AreSequenceEqual([PingResponse], responses);
    }

    [TestMethod]
    [DataRow("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":"1"}}""", DisplayName = "A string id, not the number")]
    [DataRow("""{"jsonrpc":"2.0","method":"notifications/cancelled"}""", DisplayName = "No request id")]
    [DataRow("""{"jsonrpc":"2.0","method":"notifications/other","params":{"requestId":1}}""", DisplayName = "Another notification")]
    public async Task RunAsync_NotificationThatCancelsNoCall_LeavesTheCallRunning(string notification)
    {
        (FakeMcpTool tool, WriteObservingStream output) = CreateToolThatWaitsForFirstWrite();

        string[] responses = await AnswerAsync([tool], output, CreateCall("1", "waiting"), notification, Ping);

        Assert.AreSequenceEqual([PingResponse, WaitingToolResponse], responses);
    }

    [TestMethod]
    public async Task RunAsync_SecondToolCallWithAnIdInProgress_WritesAnErrorAndAnswersTheFirst()
    {
        (FakeMcpTool tool, WriteObservingStream output) = CreateToolThatWaitsForFirstWrite();

        string[] responses = await AnswerAsync([tool], output, CreateCall("1", "waiting"), CreateCall("1", "waiting"));

        Assert.AreSequenceEqual(
            ["""{"jsonrpc":"2.0","id":1,"error":{"code":-32600,"message":"Invalid Request: a tool call with this id is in progress."}}""", WaitingToolResponse],
            responses);
    }

    [TestMethod]
    public async Task RunAsync_SessionCancelled_CancelsTheToolCallAndThrows()
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(testContext.CancellationToken);
        bool wasToolCancelled = false;
        FakeMcpTool tool = new("slow", async (_, cancellationToken) =>
        {
            await stop.CancelAsync();
            wasToolCancelled = cancellationToken.IsCancellationRequested;
            return FakeMcpTool.CreateTextResult("too late");
        });
        using NeverEndingInputStream input = new(Encoding.UTF8.GetBytes(CreateCall("1", "slow") + "\n"));
        using MemoryStream output = new();

        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateSession([tool], input, output).RunAsync(stop.Token));

        Assert.IsTrue(wasToolCancelled);
        Assert.IsEmpty(output.ToArray());
    }

    [TestMethod]
    public async Task RunAsync_OutputFailsWhileAToolRuns_CancelsTheToolAndThrows()
    {
        FakeMcpTool tool = new("slow", WaitForCancellationAsync);
        using WriteObservingStream output = new(() => throw new IOException("pipe closed"));

        IOException exception = await Assert.ThrowsExactlyAsync<IOException>(() => AnswerAsync([tool], output, CreateCall("1", "slow"), Ping));

        Assert.AreEqual("pipe closed", exception.Message);
    }

    [TestMethod]
    public async Task RunAsync_OutputFailsForAToolResponse_Throws()
    {
        using WriteObservingStream output = new(() => throw new IOException("pipe closed"));

        IOException exception = await Assert.ThrowsExactlyAsync<IOException>(
            () => AnswerAsync([FakeMcpTool.CreateEcho()], output, CreateCall("1", "echo")));

        Assert.AreEqual("pipe closed", exception.Message);
    }

    private const string WaitingToolResponse = """{"jsonrpc":"2.0","id":1,"result":{"content":[{"text":"done","type":"text"}],"isError":false}}""";

    private static (FakeMcpTool Tool, WriteObservingStream Output) CreateToolThatWaitsForFirstWrite()
    {
        TaskCompletionSource firstWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeMcpTool tool = new("waiting", async (_, cancellationToken) =>
        {
            await firstWrite.Task.WaitAsync(cancellationToken);
            return FakeMcpTool.CreateTextResult("done");
        });
        return (tool, new WriteObservingStream(() => firstWrite.TrySetResult()));
    }

    private static async Task<McpToolResult> WaitForCancellationAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return FakeMcpTool.CreateTextResult("never cancelled");
    }

    private static string CreateCall(string id, string tool, string arguments = "") =>
        $$$"""{"jsonrpc":"2.0","id":{{{id}}},"method":"tools/call","params":{"name":"{{{tool}}}"{{{arguments}}}}}""";

    private static string CreateCancellation(string requestId) =>
        $$$"""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":{{{requestId}}}}}""";

    private static McpSession CreateSession(IReadOnlyList<IMcpTool> tools, Stream input, Stream output) =>
        new(new McpServerInfo("snip-mcp", "1.2.3"), tools, input, output);

    private Task<string[]> AnswerAsync(IReadOnlyList<IMcpTool> tools, params string[] lines) => AnswerAsync(tools, new MemoryStream(), lines);

    private async Task<string[]> AnswerAsync(IReadOnlyList<IMcpTool> tools, MemoryStream output, params string[] lines)
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes(string.Join('\n', lines)));

        await CreateSession(tools, input, output).RunAsync(testContext.CancellationToken);

        return Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
