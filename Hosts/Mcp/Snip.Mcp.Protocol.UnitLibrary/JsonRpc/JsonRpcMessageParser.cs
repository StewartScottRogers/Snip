using System.Text.Json;
using System.Text.Unicode;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>Reads one line of input as a JSON-RPC 2.0 request or notification.</summary>
internal static class JsonRpcMessageParser
{
    /// <summary>Parses one message.</summary>
    /// <param name="line">The message's UTF-8 bytes.</param>
    /// <returns>The request or notification.</returns>
    /// <exception cref="JsonRpcException">The line is not JSON, or not a JSON-RPC 2.0 request or notification.</exception>
    public static JsonRpcMessage Parse(ReadOnlySpan<byte> line)
    {
        JsonElement root = ParseJson(line);
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: the message is not a JSON object.", null);
        }

        JsonElement? id = ReadId(root);
        RequireVersion(root, id);
        return new JsonRpcMessage(id, ReadMethod(root, id), ReadParams(root, id));
    }

    private static void RequireVersion(JsonElement root, JsonElement? id)
    {
        if (!root.TryGetProperty("jsonrpc", out JsonElement version) || version.ValueKind != JsonValueKind.String || !version.ValueEquals("2.0"))
        {
            throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: jsonrpc is not \"2.0\".", id);
        }
    }

    private static string ReadMethod(JsonElement root, JsonElement? id) =>
        root.TryGetProperty("method", out JsonElement method) && method.ValueKind == JsonValueKind.String
            ? method.GetString()!
            : throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: method is not a string.", id);

    private static JsonElement ParseJson(ReadOnlySpan<byte> line)
    {
        try
        {
            // JsonElement decodes a string only when it is read, so bytes that are not UTF-8, and escapes that
            // are half a surrogate pair, would otherwise throw later, while a request is being answered.
            if (Utf8.IsValid(line))
            {
                JsonElement root = JsonElement.Parse(line);
                using Utf8JsonWriter discarded = new(Stream.Null);
                root.WriteTo(discarded);
                return root;
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            // Answered below, as bytes that are not UTF-8 are.
        }

        throw new JsonRpcException(JsonRpcErrorCodes.ParseError, "Parse error", null);
    }

    private static JsonElement? ReadId(JsonElement root)
    {
        if (!root.TryGetProperty("id", out JsonElement id))
        {
            return null;
        }

        return id.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? id
            : throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: id is not a string or a number.", null);
    }

    private static JsonElement? ReadParams(JsonElement root, JsonElement? id)
    {
        if (!root.TryGetProperty("params", out JsonElement parameters) || parameters.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return parameters.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            ? parameters
            : throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: params is not an object or an array.", id);
    }
}
