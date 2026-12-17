using System.Text;

namespace Snip.Mcp.Protocol;

[TestClass]
public sealed class McpServerTests(TestContext testContext)
{
    private static readonly McpServerInfo ServerInfo = new("snip-mcp", "1.2.3");

    [TestMethod]
    public async Task RunAsync_InitializeListAndCall_WritesOneResponseLinePerRequest()
    {
        const string requests = """
            {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}
            {"jsonrpc":"2.0","method":"notifications/initialized"}
            {"jsonrpc":"2.0","id":2,"method":"tools/list"}
            {"jsonrpc":"2.0","id":"three","method":"tools/call","params":{"name":"count","arguments":{"of":[1,2]}}}

            """;
        FakeMcpTool count = new("count", (arguments, _) =>
            Task.FromResult(FakeMcpTool.CreateTextResult($"{arguments.GetProperty("of").GetArrayLength()} items")));
        using MemoryStream input = new(Encoding.UTF8.GetBytes(requests));
        using MemoryStream output = new();

        await new McpServer(ServerInfo, [count]).RunAsync(input, output, testContext.CancellationToken);

        string[] expected =
        [
            """{"jsonrpc":"2.0","id":1,"result":{"protocolVersion":"2025-06-18","capabilities":{"tools":{}},"serverInfo":{"name":"snip-mcp","version":"1.2.3"}}}""",
            """{"jsonrpc":"2.0","id":2,"result":{"tools":[{"name":"count","description":"The count tool","inputSchema":{"type":"object"}}]}}""",
            """{"jsonrpc":"2.0","id":"three","result":{"content":[{"text":"2 items","type":"text"}],"isError":false}}""",
            "",
        ];
        Assert.AreEqual(string.Join('\n', expected), Encoding.UTF8.GetString(output.ToArray()));
        Assert.IsTrue(input.CanRead);
        Assert.IsTrue(output.CanWrite);
    }

    [TestMethod]
    public void Constructor_TwoToolsWithOneName_Throws()
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => new McpServer(ServerInfo, [FakeMcpTool.CreateEcho("find"), FakeMcpTool.CreateEcho("list"), FakeMcpTool.CreateEcho("find")]));

        Assert.AreEqual("tools", exception.ParamName);
        Assert.Contains("'find'", exception.Message);
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new McpServer(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new McpServer(ServerInfo, null!));
    }

    [TestMethod]
    public async Task RunAsync_NullStream_Throws()
    {
        McpServer server = new(ServerInfo, []);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => server.RunAsync(null!, Stream.Null, testContext.CancellationToken));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => server.RunAsync(Stream.Null, null!, testContext.CancellationToken));
    }
}
