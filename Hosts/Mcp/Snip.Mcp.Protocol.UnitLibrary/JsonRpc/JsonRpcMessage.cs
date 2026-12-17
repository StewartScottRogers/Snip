using System.Text.Json;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>A JSON-RPC 2.0 request, or a notification when it has no id.</summary>
/// <param name="Id">The request's id, a JSON string or number, or null for a notification.</param>
/// <param name="Method">The method to call.</param>
/// <param name="Params">The parameters, a JSON object or array, or null when there are none.</param>
internal sealed record JsonRpcMessage(JsonElement? Id, string Method, JsonElement? Params)
{
    /// <summary>Reads one named parameter.</summary>
    /// <param name="name">The parameter's name.</param>
    /// <returns>The parameter's value, or null when the parameters are not an object or do not hold it.</returns>
    public JsonElement? FindParameter(string name) =>
        Params is { ValueKind: JsonValueKind.Object } parameters && parameters.TryGetProperty(name, out JsonElement value)
            ? value
            : null;
}
