using System.Text.Json;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>A message the server answers with a JSON-RPC error.</summary>
/// <param name="code">The JSON-RPC error code.</param>
/// <param name="message">The error message sent to the client.</param>
/// <param name="id">The id of the request the error answers, or null when none could be read.</param>
internal sealed class JsonRpcException(int code, string message, JsonElement? id) : Exception(message)
{
    /// <summary>The JSON-RPC error code.</summary>
    public int Code { get; } = code;

    /// <summary>The id of the request the error answers, or null when none could be read.</summary>
    public JsonElement? Id { get; } = id;
}
