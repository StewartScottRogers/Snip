using System.Text.Json;
using System.Text.Json.Serialization;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>A JSON-RPC 2.0 response that carries an error.</summary>
/// <param name="Id">The id of the request it answers, written as null when none could be read.</param>
/// <param name="Error">The error.</param>
internal sealed record JsonRpcErrorResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] JsonElement? Id,
    JsonRpcError Error)
{
    /// <summary>The JSON-RPC version, always <c>2.0</c>.</summary>
    [JsonPropertyName("jsonrpc")]
    [JsonPropertyOrder(-1)]
    public string Version => "2.0";
}
