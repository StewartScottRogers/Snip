using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>Runs the built <c>snip-mcp</c> as a child process and talks MCP to it.</summary>
[TestClass]
public sealed class SnipMcpServerTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_InitializeListAndCallFind_AnswersEachAndExitsWhenInputEnds()
    {
        using Process server = StartServer();
        try
        {
            Task<string> standardError = server.StandardError.ReadToEndAsync(TestContext.CancellationToken);

            JsonElement initialized = await RequestAsync(server, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""");
            await server.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
            JsonElement listed = await RequestAsync(server, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""");
            JsonElement called = await RequestAsync(server, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"snip_find","arguments":{"arguments":["--version"]}}}""");
            server.StandardInput.Close();
            await server.WaitForExitAsync(TestContext.CancellationToken);

            Assert.AreEqual("snip-mcp", initialized.GetProperty("serverInfo").GetProperty("name").GetString());
            Assert.Contains("snip_find", listed.GetProperty("tools").EnumerateArray().Select(tool => tool.GetProperty("name").GetString()));
            AssertCommandRan(called);
            Assert.AreEqual(0, server.ExitCode);
            Assert.AreEqual(string.Empty, await standardError);
        }
        finally
        {
            if (!server.HasExited)
            {
                server.Kill(entireProcessTree: true);
            }
        }
    }

    // What snip find prints is its own tests' business; here it only has to have run and answered in the result's shape.
    private static void AssertCommandRan(JsonElement result)
    {
        JsonElement structured = result.GetProperty("structuredContent");
        Assert.IsFalse(result.GetProperty("isError").GetBoolean());
        Assert.AreEqual(JsonValueKind.Number, structured.GetProperty("exitCode").ValueKind);
        Assert.AreNotEqual(string.Empty, structured.GetProperty("standardOutput").GetString() + structured.GetProperty("standardError").GetString());
    }

    private static Process StartServer()
    {
        ProcessStartInfo start = new("dotnet", [Path.Combine(AppContext.BaseDirectory, "Snip.Mcp.dll")])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
        };
        return Process.Start(start)!;
    }

    private async Task<JsonElement> RequestAsync(Process server, string request)
    {
        await server.StandardInput.WriteLineAsync(request.AsMemory(), TestContext.CancellationToken);
        await server.StandardInput.FlushAsync(TestContext.CancellationToken);
        string? response = await server.StandardOutput.ReadLineAsync(TestContext.CancellationToken);
        Assert.IsNotNull(response, "snip-mcp closed its output without answering.");
        return JsonElement.Parse(response).GetProperty("result");
    }
}
