using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Snip.Mcp.Protocol.JsonRpc;

namespace Snip.Mcp.Protocol;

/// <summary>Writes every response without reflection, so the server runs as native AOT.</summary>
// The source generator writes this class's code, with branches for options and converters the context never sets,
// so no test can reach them. The tests read every type it writes back from the server's output.
[ExcludeFromCodeCoverage(Justification = "The JSON source generator writes every member (ADR-0006).")]
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Serialization,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(JsonRpcSuccessResponse))]
[JsonSerializable(typeof(JsonRpcErrorResponse))]
[JsonSerializable(typeof(McpInitializeResult))]
[JsonSerializable(typeof(McpToolListResult))]
[JsonSerializable(typeof(McpToolResult))]
internal sealed partial class McpJsonContext : JsonSerializerContext;
