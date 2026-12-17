using System.Text.Json;
using Snip.Mcp.Protocol;

namespace Snip.Mcp;

/// <summary>Offers one of a <see cref="SnipToolCatalogue"/>'s tools to the MCP server.</summary>
/// <param name="tool">The tool, as <paramref name="catalogue"/> lists it.</param>
/// <param name="catalogue">Runs the tool's calls.</param>
internal sealed class SnipMcpTool(SnipTool tool, SnipToolCatalogue catalogue) : IMcpTool
{
    /// <inheritdoc/>
    public string Name => tool.Name;

    /// <inheritdoc/>
    public string Description => tool.Description;

    /// <inheritdoc/>
    public JsonElement InputSchema => tool.InputSchema;

    /// <summary>Runs the command on the calling thread and returns once it has ended.</summary>
    /// <param name="arguments">The call's arguments object.</param>
    /// <param name="cancellationToken">Cancels a long-running command.</param>
    /// <returns>The exit code and both output streams as one JSON object, as text and as structured content.</returns>
    public Task<McpToolResult> CallAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        // Never null: the catalogue listed this tool, so it knows the name.
        SnipToolResult result = catalogue.CallTool(tool.Name, arguments, cancellationToken)!;
        string json = result.ToJson();
        return Task.FromResult(new McpToolResult([new McpTextContent(json)], result.IsError, JsonElement.Parse(json)));
    }
}
