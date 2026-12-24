using System.Collections.Concurrent;
using System.Text.Json;
using Snip.Mcp.Protocol.JsonRpc;

namespace Snip.Mcp.Protocol;

/// <summary>One client's conversation with the server, from its first message to the end of the input.</summary>
/// <param name="serverInfo">The name and version sent in the <c>initialize</c> result.</param>
/// <param name="tools">The tools offered, each with its own name.</param>
/// <param name="input">The client's messages.</param>
/// <param name="output">Receives the responses.</param>
internal sealed class McpSession(McpServerInfo serverInfo, IReadOnlyList<IMcpTool> tools, Stream input, Stream output)
{
    /// <summary>
    /// The most tool calls in progress at once; one more is refused with a tool error (ADR-0348). A call is in progress until its
    /// response is being written, so with a limit on each call's result it bounds the memory they take together.
    /// </summary>
    internal const int MaximumCallsInProgress = 16;

    private static readonly string[] SupportedProtocolVersions = ["2024-11-05", "2025-03-26", "2025-06-18", "2025-11-25"];

    private static readonly JsonElement EmptyObject = JsonElement.Parse("{}");

    private readonly MessageLineReader _lineReader = new(input);

    private readonly SemaphoreSlim _writeLock = new(1, 1);

    // The tool calls that can still be cancelled, by the JSON text of their id, so that 1 and "1" differ.
    // Whoever removes a call settles it: the call itself, which then answers, or a cancellation, which silences it.
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancellableCalls = new(StringComparer.Ordinal);

    private readonly List<Task> _toolCalls = [];

    private int _callsInProgress;

    /// <summary>Answers messages until the input ends and every tool call in progress has been answered.</summary>
    /// <param name="cancellationToken">Stops the session and cancels the tool calls in progress.</param>
    /// <returns>A task that ends when the session has.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task answering = AnswerMessagesAsync(stop.Token);
        await answering.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!answering.IsCompletedSuccessfully)
        {
            await stop.CancelAsync();
        }

        await Task.WhenAll([answering, .. _toolCalls]);
    }

    private async Task AnswerMessagesAsync(CancellationToken cancellationToken)
    {
        while (await AnswerNextMessageAsync(cancellationToken))
        {
            // A call that failed to write its response stays, so that RunAsync reports it.
            _toolCalls.RemoveAll(call => call.IsCompletedSuccessfully);
        }
    }

    private async Task<bool> AnswerNextMessageAsync(CancellationToken cancellationToken)
    {
        try
        {
            byte[]? line = await _lineReader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                return false;
            }

            JsonRpcMessage message = JsonRpcMessageParser.Parse(line);
            if (message.Id is { } id)
            {
                await AnswerRequestAsync(message, id, cancellationToken);
            }
            else
            {
                HandleNotification(message);
            }
        }
        catch (JsonRpcException exception)
        {
            JsonRpcErrorResponse response = new(exception.Id, new JsonRpcError(exception.Code, exception.Message));
            await WriteLineAsync(() => JsonSerializer.SerializeToUtf8Bytes(response, McpJsonContext.Default.JsonRpcErrorResponse), cancellationToken);
        }

        return true;
    }

    private async Task AnswerRequestAsync(JsonRpcMessage request, JsonElement id, CancellationToken cancellationToken)
    {
        switch (request.Method)
        {
            case "initialize":
                await WriteResultAsync(id, Initialize(request), cancellationToken);
                break;
            case "ping":
                await WriteResultAsync(id, EmptyObject, cancellationToken);
                break;
            case "tools/list":
                await WriteResultAsync(id, ListTools(), cancellationToken);
                break;
            case "tools/call" when Volatile.Read(ref _callsInProgress) >= MaximumCallsInProgress:
                await WriteResultAsync(id, RefuseToolCall(), cancellationToken);
                break;
            case "tools/call":
                StartToolCall(request, id, cancellationToken);
                break;
            default:
                throw new JsonRpcException(JsonRpcErrorCodes.MethodNotFound, $"Method not found: {request.Method}", id);
        }
    }

    private void HandleNotification(JsonRpcMessage notification)
    {
        if (notification.Method == "notifications/cancelled"
            && notification.FindParameter("requestId") is { } requestId
            && _cancellableCalls.TryRemove(requestId.GetRawText(), out CancellationTokenSource? cancellation))
        {
            // Not disposed: the call may still be using its token.
            cancellation.Cancel();
        }
    }

    private JsonElement Initialize(JsonRpcMessage request)
    {
        if (request.FindParameter("protocolVersion") is not { ValueKind: JsonValueKind.String } requestedVersion)
        {
            throw new JsonRpcException(JsonRpcErrorCodes.InvalidParams, "Invalid params: protocolVersion is not a string.", request.Id);
        }

        string version = SupportedProtocolVersions.FirstOrDefault(requestedVersion.ValueEquals, SupportedProtocolVersions[^1]);
        McpInitializeResult result = new(version, new McpServerCapabilities(new McpToolsCapability()), serverInfo);
        return JsonSerializer.SerializeToElement(result, McpJsonContext.Default.McpInitializeResult);
    }

    private JsonElement ListTools()
    {
        McpToolListResult result = new([.. tools.Select(tool => new McpToolListing(tool.Name, tool.Description, tool.InputSchema))]);
        return JsonSerializer.SerializeToElement(result, McpJsonContext.Default.McpToolListResult);
    }

    private static JsonElement RefuseToolCall() => SerializeToolResult(new McpToolResult(
        [new McpTextContent($"The call was not started: {MaximumCallsInProgress} tool calls are in progress, the most at once. Call again when one of them has been answered.")],
        IsError: true));

    private void StartToolCall(JsonRpcMessage request, JsonElement id, CancellationToken cancellationToken)
    {
        IMcpTool tool = FindTool(request);
        JsonElement arguments = ReadArguments(request);
        CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (!_cancellableCalls.TryAdd(id.GetRawText(), cancellation))
        {
            cancellation.Dispose();
            throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, "Invalid Request: a tool call with this id is in progress.", id);
        }

        Interlocked.Increment(ref _callsInProgress);

        // On its own task, so that a slow tool holds up neither the cancellation that stops it nor other calls.
        _toolCalls.Add(Task.Run(() => AnswerToolCallAsync(tool, arguments, id, cancellation, cancellationToken), CancellationToken.None));
    }

    private IMcpTool FindTool(JsonRpcMessage request)
    {
        if (request.FindParameter("name") is not { ValueKind: JsonValueKind.String } name)
        {
            throw new JsonRpcException(JsonRpcErrorCodes.InvalidParams, "Invalid params: name is not a string.", request.Id);
        }

        return tools.FirstOrDefault(tool => name.ValueEquals(tool.Name))
            ?? throw new JsonRpcException(JsonRpcErrorCodes.InvalidParams, $"Unknown tool: {name.GetString()}", request.Id);
    }

    private static JsonElement ReadArguments(JsonRpcMessage request) => request.FindParameter("arguments") switch
    {
        null or { ValueKind: JsonValueKind.Null } => EmptyObject,
        { ValueKind: JsonValueKind.Object } arguments => arguments,
        _ => throw new JsonRpcException(JsonRpcErrorCodes.InvalidParams, "Invalid params: arguments is not an object.", request.Id),
    };

    private async Task AnswerToolCallAsync(
        IMcpTool tool,
        JsonElement arguments,
        JsonElement id,
        CancellationTokenSource cancellation,
        CancellationToken sessionToken)
    {
        McpToolResult result = await CallToolAsync(tool, arguments, cancellation.Token);
        if (_cancellableCalls.TryRemove(KeyValuePair.Create(id.GetRawText(), cancellation)))
        {
            cancellation.Dispose();

            // The response is several times as large as the result, so only the call whose turn it is to write makes one. The
            // call ends before the client can see its answer, so a client that then calls again is not refused.
            await WriteLineAsync(
                () =>
                {
                    Interlocked.Decrement(ref _callsInProgress);
                    return SerializeResponse(id, SerializeToolResult(result));
                },
                sessionToken);
        }
        else
        {
            Interlocked.Decrement(ref _callsInProgress);
        }
    }

    private static async Task<McpToolResult> CallToolAsync(IMcpTool tool, JsonElement arguments, CancellationToken cancellationToken)
    {
        try
        {
            return await tool.CallAsync(arguments, cancellationToken);
        }
        catch (Exception exception)
        {
            return new McpToolResult([new McpTextContent($"The tool {tool.Name} threw {exception.GetType().Name}: {exception.Message}")], IsError: true);
        }
    }

    private Task WriteResultAsync(JsonElement id, JsonElement result, CancellationToken cancellationToken) =>
        WriteLineAsync(() => SerializeResponse(id, result), cancellationToken);

    private static JsonElement SerializeToolResult(McpToolResult result) =>
        JsonSerializer.SerializeToElement(result, McpJsonContext.Default.McpToolResult);

    private static byte[] SerializeResponse(JsonElement id, JsonElement result) =>
        JsonSerializer.SerializeToUtf8Bytes(new JsonRpcSuccessResponse(id, result), McpJsonContext.Default.JsonRpcSuccessResponse);

    private async Task WriteLineAsync(Func<byte[]> createResponse, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await output.WriteAsync((byte[])[.. createResponse(), (byte)'\n'], cancellationToken);
            await output.FlushAsync(cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
