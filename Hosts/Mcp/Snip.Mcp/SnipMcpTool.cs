using System.Text;
using System.Text.Json;
using Snip.Mcp.Protocol;

namespace Snip.Mcp;

/// <summary>Offers one of a <see cref="SnipToolCatalogue"/>'s tools to the MCP server.</summary>
/// <param name="tool">The tool, as the catalogue lists it.</param>
/// <param name="runner">Runs the tool's calls.</param>
internal sealed class SnipMcpTool(SnipTool tool, CallWorkerRunner runner) : IMcpTool
{
    /// <inheritdoc/>
    public string Name => tool.Name;

    /// <inheritdoc/>
    public string Description => tool.Description;

    /// <inheritdoc/>
    public JsonElement InputSchema => tool.InputSchema;

    /// <summary>Runs the command in a process of its own and returns once that has ended.</summary>
    /// <param name="arguments">The call's arguments object.</param>
    /// <param name="cancellationToken">Ends the process.</param>
    /// <returns>The exit code and both output streams as one JSON object, as text and as structured content.</returns>
    public async Task<McpToolResult> CallAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        CallWorkerAnswer answer = await runner.CallAsync(tool.Name, arguments, cancellationToken);
        return new McpToolResult([new McpTextContent(Encoding.UTF8.GetString(answer.Json))], answer.IsError, JsonElement.Parse(answer.Json));
    }
}
