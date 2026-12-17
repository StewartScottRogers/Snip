namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>The JSON-RPC 2.0 error codes the server answers with.</summary>
internal static class JsonRpcErrorCodes
{
    /// <summary>The line is not JSON.</summary>
    public const int ParseError = -32700;

    /// <summary>The JSON is not a JSON-RPC 2.0 request or notification.</summary>
    public const int InvalidRequest = -32600;

    /// <summary>The server has no such method.</summary>
    public const int MethodNotFound = -32601;

    /// <summary>The method's parameters are missing or of the wrong kind.</summary>
    public const int InvalidParams = -32602;
}
