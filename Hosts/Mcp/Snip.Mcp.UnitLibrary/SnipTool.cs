using System.Text.Json;

namespace Snip.Mcp;

/// <summary>One MCP tool as <c>tools/list</c> describes it.</summary>
/// <param name="Name">The tool name, such as <c>snip_find</c>.</param>
/// <param name="Description">What the tool does, which upstream's options it takes, and whether it is ported yet.</param>
/// <param name="InputSchema">The JSON Schema of the tool's arguments object.</param>
public sealed record SnipTool(string Name, string Description, JsonElement InputSchema);
