using System.Text.Json;

namespace Snip.Mcp.Protocol;

/// <summary>One tool in a <c>tools/list</c> result.</summary>
/// <param name="Name">The tool's name.</param>
/// <param name="Description">What the tool does.</param>
/// <param name="InputSchema">The JSON Schema object of its arguments.</param>
internal sealed record McpToolListing(string Name, string Description, JsonElement InputSchema);
