using System.Text.Json;

namespace Snip.Mcp;

/// <summary>What the server tells a call's worker process.</summary>
/// <param name="ServerProcessId">The server, without which the worker has nobody to answer.</param>
/// <param name="MemoryLimit">The most bytes the worker's managed heap may take.</param>
/// <param name="ToolName">The tool called.</param>
/// <param name="Arguments">The call's arguments object.</param>
internal sealed record CallWorkerRequest(int ServerProcessId, long MemoryLimit, string ToolName, JsonElement Arguments);
