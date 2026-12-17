namespace Snip.Mcp.Protocol;

/// <summary>The result of <c>tools/list</c>.</summary>
/// <param name="Tools">Every tool, on one page.</param>
internal sealed record McpToolListResult(IReadOnlyList<McpToolListing> Tools);
