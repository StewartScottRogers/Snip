namespace Snip.Mcp.Protocol;

/// <summary>The name and version the server gives in its <c>initialize</c> result.</summary>
/// <param name="Name">The server's name.</param>
/// <param name="Version">The server's version.</param>
public sealed record McpServerInfo(string Name, string Version);
