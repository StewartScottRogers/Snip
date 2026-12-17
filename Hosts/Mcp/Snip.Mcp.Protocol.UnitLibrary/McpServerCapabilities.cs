namespace Snip.Mcp.Protocol;

/// <summary>What the server offers, sent in its <c>initialize</c> result.</summary>
/// <param name="Tools">The <c>tools</c> capability.</param>
internal sealed record McpServerCapabilities(McpToolsCapability Tools);
