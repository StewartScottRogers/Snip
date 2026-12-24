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

    // ADR-0348: more calls at once than the server runs, each with more output than it returns, and then one it answers.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_CallsThatWriteTooMuch_AreStoppedAndTheNextCallIsAnswered()
    {
        const string TooMuch = """{"arguments":["-n","range(200000)"]}""";
        const string Small = """{"arguments":["-n","1+1"]}""";
        using Process server = StartServer();
        try
        {
            JsonElement before = await RequestAsync(server, CreateJsonCall(1, Small));
            JsonElement stopped = await RequestAsync(server, CreateJsonCall(2, TooMuch));
            JsonElement next = await RequestAsync(server, CreateJsonCall(3, Small));
            await server.StandardInput.WriteLineAsync(string.Join('\n', Enumerable.Range(100, 40).Select(id => CreateJsonCall(id, TooMuch))));
            await server.StandardInput.FlushAsync(TestContext.CancellationToken);
            for (int call = 0; call < 40; call++)
            {
                Assert.IsTrue((await ReadResultAsync(server)).GetProperty("isError").GetBoolean());
            }

            JsonElement last = await RequestAsync(server, CreateJsonCall(4, Small));
            server.StandardInput.Close();
            await server.WaitForExitAsync(TestContext.CancellationToken);

            Assert.IsTrue(stopped.GetProperty("isError").GetBoolean());
            StringAssert.Contains(stopped.GetProperty("structuredContent").GetProperty("standardError").GetString(), "more than 500,000 characters");
            Assert.IsFalse(before.GetProperty("isError").GetBoolean());
            Assert.AreEqual("2", before.GetProperty("structuredContent").GetProperty("standardOutput").GetString()?.TrimEnd());
            Assert.AreEqual(before.GetRawText(), next.GetRawText());
            Assert.AreEqual(before.GetRawText(), last.GetRawText());
            Assert.AreEqual(0, server.ExitCode);
        }
        finally
        {
            if (!server.HasExited)
            {
                server.Kill(entireProcessTree: true);
            }
        }
    }

    private static string CreateJsonCall(int id, string arguments) =>
        $$$"""{"jsonrpc":"2.0","id":{{{id}}},"method":"tools/call","params":{"name":"snip_json","arguments":{{{arguments}}}}}""";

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
        return await ReadResultAsync(server);
    }

    private async Task<JsonElement> ReadResultAsync(Process server)
    {
        string? response = await server.StandardOutput.ReadLineAsync(TestContext.CancellationToken);
        Assert.IsNotNull(response, "snip-mcp closed its output without answering.");
        return JsonElement.Parse(response).GetProperty("result");
    }
}
