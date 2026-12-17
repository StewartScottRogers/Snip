using System.Text.Json;
using System.Text.Json.Serialization;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>A JSON-RPC 2.0 response that carries a result.</summary>
/// <param name="Id">The id of the request it answers.</param>
/// <param name="Result">The method's result.</param>
internal sealed record JsonRpcSuccessResponse(JsonElement Id, JsonElement Result)
{
    /// <summary>The JSON-RPC version, always <c>2.0</c>.</summary>
    [JsonPropertyName("jsonrpc")]
    [JsonPropertyOrder(-1)]
    public string Version => "2.0";
}
