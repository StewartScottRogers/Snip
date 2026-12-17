using System.Text.Json;

namespace Snip.Mcp.Protocol;

/// <summary>A tool whose answer is the function a test gives it.</summary>
internal sealed class FakeMcpTool(string name, Func<JsonElement, CancellationToken, Task<McpToolResult>> call) : IMcpTool
{
    public string Name => name;

    public string Description => $"The {name} tool";

    public JsonElement InputSchema { get; } = JsonElement.Parse("""{"type":"object"}""");

    public Task<McpToolResult> CallAsync(JsonElement arguments, CancellationToken cancellationToken) => call(arguments, cancellationToken);

    /// <summary>Creates a tool that answers with its arguments' JSON text.</summary>
    public static FakeMcpTool CreateEcho(string name = "echo") => new(name, (arguments, _) => Task.FromResult(CreateTextResult(arguments.GetRawText())));

    public static McpToolResult CreateTextResult(string text) => new([new McpTextContent(text)], IsError: false);
}
