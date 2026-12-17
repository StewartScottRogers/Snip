using System.Text.Json;

namespace Snip.Mcp.Protocol;

/// <summary>A tool the server lists in <c>tools/list</c> and runs on <c>tools/call</c>.</summary>
public interface IMcpTool
{
    /// <summary>The name a client calls the tool by, unique in its server.</summary>
    string Name { get; }

    /// <summary>What the tool does, for the model that chooses it.</summary>
    string Description { get; }

    /// <summary>The JSON Schema object that describes the tool's arguments.</summary>
    JsonElement InputSchema { get; }

    /// <summary>Runs the tool. The server may run several calls at once, each on a thread-pool thread.</summary>
    /// <param name="arguments">The call's arguments, always a JSON object. They are not checked against <see cref="InputSchema"/>.</param>
    /// <param name="cancellationToken">Cancelled when the client cancels the call or the server stops.</param>
    /// <returns>The result sent to the client.</returns>
    Task<McpToolResult> CallAsync(JsonElement arguments, CancellationToken cancellationToken);
}
