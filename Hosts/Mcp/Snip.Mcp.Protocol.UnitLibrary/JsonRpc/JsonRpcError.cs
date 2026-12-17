namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>The <c>error</c> member of a JSON-RPC error response.</summary>
/// <param name="Code">The JSON-RPC error code.</param>
/// <param name="Message">What was wrong, in one sentence.</param>
internal sealed record JsonRpcError(int Code, string Message);
