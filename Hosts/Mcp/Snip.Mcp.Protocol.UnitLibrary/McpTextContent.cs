namespace Snip.Mcp.Protocol;

/// <summary>One block of text in a tool's result.</summary>
/// <param name="Text">The text.</param>
public sealed record McpTextContent(string Text)
{
    /// <summary>The MCP content type, always <c>text</c>.</summary>
    public string Type => "text";
}
