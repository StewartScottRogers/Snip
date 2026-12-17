namespace Snip.Mcp.Protocol;

/// <summary>The result of <c>initialize</c>.</summary>
/// <param name="ProtocolVersion">The MCP revision the server answers with.</param>
/// <param name="Capabilities">What the server offers.</param>
/// <param name="ServerInfo">The server's name and version.</param>
internal sealed record McpInitializeResult(string ProtocolVersion, McpServerCapabilities Capabilities, McpServerInfo ServerInfo);
