using System.Text.Json;

namespace Snip.Mcp.Protocol;

/// <summary>The result of a tool call.</summary>
/// <param name="Content">The text blocks the model reads.</param>
/// <param name="IsError">Whether the tool failed.</param>
/// <param name="StructuredContent">The same result as a JSON object for programs, or null to send none.</param>
public sealed record McpToolResult(IReadOnlyList<McpTextContent> Content, bool IsError, JsonElement? StructuredContent = null);
